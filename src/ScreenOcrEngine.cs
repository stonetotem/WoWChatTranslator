using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace WowChatTranslator
{
    public class ScreenOcrEngine : IDisposable
    {
        private OcrEngine _ocrEngine;
        private ulong _lastFrameHash;
        private bool _hasLastFrame;
        private string _activeLanguageTag;
        private bool _isEnglishPreferredAvailable;

        public string ActiveLanguageTag { get { return _activeLanguageTag ?? "desconocido"; } }
        public bool IsEnglishAvailable { get { return _isEnglishPreferredAvailable; } }

        public ScreenOcrEngine()
        {
            InitializeEngine();
        }

        private void InitializeEngine()
        {
            var langs = OcrEngine.AvailableRecognizerLanguages;
            Language chosen = null;
            _isEnglishPreferredAvailable = false;

            if (langs != null)
            {
                foreach (var lang in langs)
                {
                    if (lang.LanguageTag.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = lang;
                        _isEnglishPreferredAvailable = true;
                        break;
                    }
                }

                if (chosen == null && langs.Count > 0)
                {
                    // Preferir cualquier idioma de alfabeto latino (es, pt, fr, de, etc.)
                    foreach (var lang in langs)
                    {
                        if (lang.LanguageTag.StartsWith("es", StringComparison.OrdinalIgnoreCase) ||
                            lang.LanguageTag.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ||
                            lang.LanguageTag.StartsWith("fr", StringComparison.OrdinalIgnoreCase) ||
                            lang.LanguageTag.StartsWith("de", StringComparison.OrdinalIgnoreCase))
                        {
                            chosen = lang;
                            break;
                        }
                    }
                    if (chosen == null) chosen = langs[0];
                }
            }

            if (chosen != null)
            {
                _ocrEngine = OcrEngine.TryCreateFromLanguage(chosen);
                _activeLanguageTag = chosen.LanguageTag;
            }

            if (_ocrEngine == null)
            {
                _ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
                _activeLanguageTag = _ocrEngine != null ? _ocrEngine.RecognizerLanguage.LanguageTag : "ninguno";
            }
        }

        public void ResetFrameCache()
        {
            _hasLastFrame = false;
            _lastFrameHash = 0;
        }

        /// <summary>
        /// Captura la región indicada de pantalla. Devuelve null si no hubo cambios visuales desde la última captura.
        /// </summary>
        public Bitmap CaptureRegionIfChanged(Rectangle region, out bool changed)
        {
            changed = false;
            if (region.Width < 16 || region.Height < 12) return null;

            Bitmap bmp = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb);
            try
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(region.Left, region.Top, 0, 0, region.Size, CopyPixelOperation.SourceCopy);
                }

                ulong hash = ComputeFastBitmapHash(bmp);
                if (_hasLastFrame && hash == _lastFrameHash)
                {
                    bmp.Dispose();
                    return null;
                }

                _lastFrameHash = hash;
                _hasLastFrame = true;
                changed = true;
                return bmp;
            }
            catch
            {
                bmp.Dispose();
                return null;
            }
        }

        /// <summary>
        /// Calcula un hash FNV-1a rápido muestreando píxeles del bitmap para omitir OCR cuando el chat está quieto.
        /// </summary>
        public static ulong ComputeFastBitmapHash(Bitmap bmp)
        {
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int byteCount = Math.Abs(data.Stride) * bmp.Height;
                byte[] buffer = new byte[byteCount];
                Marshal.Copy(data.Scan0, buffer, 0, byteCount);

                ulong hash = 14695981039346656037UL;
                // Muestreo de paso 8 bytes (cada 2 píxeles) con cuantización leve para ignorar ruido mínimo de 1 bit
                for (int i = 0; i < byteCount; i += 8)
                {
                    byte b = (byte)(buffer[i] & 0xF8);
                    byte g = (i + 1 < byteCount) ? (byte)(buffer[i + 1] & 0xF8) : (byte)0;
                    byte r = (i + 2 < byteCount) ? (byte)(buffer[i + 2] & 0xF8) : (byte)0;
                    hash ^= b;
                    hash *= 1099511628211UL;
                    hash ^= g;
                    hash *= 1099511628211UL;
                    hash ^= r;
                    hash *= 1099511628211UL;
                }
                return hash;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        /// <summary>
        /// Preprocesa la captura de chat de WoW (escalado 2x + inversión/contraste si es fondo oscuro)
        /// y ejecuta Windows.Media.Ocr completamente en memoria (sin escribir a disco).
        /// </summary>
        public async Task<List<string>> RecognizeLinesAsync(Bitmap sourceBitmap)
        {
            var lines = new List<string>();
            if (_ocrEngine == null || sourceBitmap == null) return lines;

            using (Bitmap processed = PreprocessForWowChat(sourceBitmap))
            {
                byte[] bgraBytes = ExtractBgraBytes(processed);
                IBuffer winBuffer;
                using (var writer = new DataWriter())
                {
                    writer.WriteBytes(bgraBytes);
                    winBuffer = writer.DetachBuffer();
                }

                using (SoftwareBitmap softBmp = SoftwareBitmap.CreateCopyFromBuffer(
                    winBuffer,
                    BitmapPixelFormat.Bgra8,
                    processed.Width,
                    processed.Height,
                    BitmapAlphaMode.Premultiplied))
                {
                    OcrResult result = await AwaitWinRtAsync(_ocrEngine.RecognizeAsync(softBmp)).ConfigureAwait(false);
                    if (result != null && result.Lines != null)
                    {
                        foreach (OcrLine line in result.Lines)
                        {
                            string text = line.Text != null ? line.Text.Trim() : "";
                            if (text.Length > 0)
                            {
                                lines.Add(text);
                            }
                        }
                    }
                }
            }

            return lines;
        }

        private static Task<T> AwaitWinRtAsync<T>(IAsyncOperation<T> op)
        {
            var tcs = new TaskCompletionSource<T>();
            op.Completed = delegate(IAsyncOperation<T> info, AsyncStatus status)
            {
                if (status == AsyncStatus.Completed)
                {
                    tcs.TrySetResult(info.GetResults());
                }
                else if (status == AsyncStatus.Canceled)
                {
                    tcs.TrySetCanceled();
                }
                else
                {
                    tcs.TrySetException(info.ErrorCode ?? new Exception("WinRT OCR error."));
                }
            };
            return tcs.Task;
        }

        private static Bitmap PreprocessForWowChat(Bitmap src)
        {
            // Escalar 2x (punto óptimo de precisión/velocidad en Windows OCR para fuentes de 10-14px)
            int scale = (src.Height < 480 && src.Width < 1300) ? 2 : 1;
            int w = src.Width * scale;
            int h = src.Height * scale;

            Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, 0, 0, w, h);
            }

            // Preprocesamiento adaptativo por histograma (percentil 70):
            // Elimina el ruido del terreno 3D detrás del chat semitransparente de WoW y aísla las letras nítidas.
            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData data = dst.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int byteCount = Math.Abs(data.Stride) * h;
                byte[] px = new byte[byteCount];
                Marshal.Copy(data.Scan0, px, 0, byteCount);

                int[] hist = new int[256];
                int pixelCount = w * h;
                for (int i = 0; i < byteCount; i += 4)
                {
                    int maxC = Math.Max(px[i + 2], Math.Max(px[i + 1], px[i]));
                    hist[maxC]++;
                }

                // Percentil 70 estima el brillo dominante del fondo de la caja de chat
                int acc = 0;
                int bgP70 = 40;
                int target70 = (pixelCount * 70) / 100;
                for (int v = 0; v < 256; v++)
                {
                    acc += hist[v];
                    if (acc >= target70)
                    {
                        bgP70 = v;
                        break;
                    }
                }

                bool lightDocumentBg = (bgP70 >= 175);

                if (lightDocumentBg)
                {
                    // Fondo claro real (ej. pruebas sobre ventanas blancas o texto oscuro sobre fondo claro)
                    for (int i = 0; i < byteCount; i += 4)
                    {
                        byte b = px[i];
                        byte g = px[i + 1];
                        byte r = px[i + 2];
                        int lum = (int)(0.299 * r + 0.587 * g + 0.114 * b);
                        int val = (int)((lum - 20) * 1.15);
                        if (val < 0) val = 0;
                        if (val > 255) val = 255;
                        byte v = (byte)val;
                        px[i] = v;
                        px[i + 1] = v;
                        px[i + 2] = v;
                        px[i + 3] = 255;
                    }
                }
                else
                {
                    // Chat de WoW (fondo oscuro o semitransparente con ruido de terreno):
                    // Eleva el piso justo por encima del fondo (bgP70 + 18) e invierte a texto oscuro sobre blanco puro.
                    int floor = Math.Min(132, bgP70 + 18);
                    double gain = 255.0 / Math.Max(60, 240 - floor);

                    for (int i = 0; i < byteCount; i += 4)
                    {
                        byte b = px[i];
                        byte g = px[i + 1];
                        byte r = px[i + 2];

                        int lum = (int)(0.299 * r + 0.587 * g + 0.114 * b);
                        int maxC = Math.Max(r, Math.Max(g, b));
                        int val = (lum + maxC * 2) / 3;

                        int stretched = (int)((val - floor) * gain);
                        if (stretched < 0) stretched = 0;
                        if (stretched > 255) stretched = 255;

                        byte inv = (byte)(255 - stretched);
                        px[i] = inv;
                        px[i + 1] = inv;
                        px[i + 2] = inv;
                        px[i + 3] = 255;
                    }
                }

                Marshal.Copy(px, 0, data.Scan0, byteCount);
            }
            finally
            {
                dst.UnlockBits(data);
            }

            return dst;
        }

        private static byte[] ExtractBgraBytes(Bitmap bmp)
        {
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = Math.Abs(data.Stride);
                int rowBytes = bmp.Width * 4;
                byte[] output = new byte[rowBytes * bmp.Height];

                if (stride == rowBytes)
                {
                    Marshal.Copy(data.Scan0, output, 0, output.Length);
                }
                else
                {
                    for (int y = 0; y < bmp.Height; y++)
                    {
                        IntPtr rowPtr = IntPtr.Add(data.Scan0, y * data.Stride);
                        Marshal.Copy(rowPtr, output, y * rowBytes, rowBytes);
                    }
                }
                return output;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        public void Dispose()
        {
            _ocrEngine = null;
        }
    }
}
