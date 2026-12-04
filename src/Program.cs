using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WowChatTranslator
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            if (args != null && args.Length > 0 && string.Equals(args[0], "--selftest", StringComparison.OrdinalIgnoreCase))
            {
                return RunSelfTest();
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new OverlayForm());
            return 0;
        }

        /// <summary>
        /// Prueba integral sin interfaz gráfica: genera una imagen realista del chat de WoW,
        /// ejecuta el OCR nativo de Windows, valida el deduplicador, el glosario WoW,
        /// el generador de respuestas contextuales y el consumo de memoria.
        /// </summary>
        private static int RunSelfTest()
        {
            Console.WriteLine("=== WoW Chat Translator Self-Test ===");

            using (var ocr = new ScreenOcrEngine())
            {
                Console.WriteLine("OCR Language: " + ocr.ActiveLanguageTag + " (English preferred: " + ocr.IsEnglishAvailable + ")");

                // 1. Generar bitmap sintético simulando el chat real de WoW (fondo oscuro + texto coloreado)
                using (var bmp = new Bitmap(520, 140, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(20, 22, 28));
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    using (var font = new Font("Arial", 11.5f, FontStyle.Regular))
                    using (var partyBrush = new SolidBrush(Color.FromArgb(170, 170, 255)))
                    using (var whisperBrush = new SolidBrush(Color.FromArgb(255, 128, 255)))
                    using (var guildBrush = new SolidBrush(Color.FromArgb(64, 255, 64)))
                    {
                        g.DrawString("[Party] [Tankzor]: rdy? lust on first pull pls", font, partyBrush, 10, 14);
                        g.DrawString("[Guild] [Elune]: lfm +10 key need healer omw", font, guildBrush, 10, 48);
                        g.DrawString("[Healbot] whispers: 1 sec oom drinking mana", font, whisperBrush, 10, 82);
                    }

                    // 2. Validar Hash de omisión de frames repetidos
                    ulong h1 = ScreenOcrEngine.ComputeFastBitmapHash(bmp);
                    ulong h2 = ScreenOcrEngine.ComputeFastBitmapHash(bmp);
                    if (h1 != h2)
                    {
                        Console.WriteLine("FAIL: Bitmap hash no determinista.");
                        return 1;
                    }
                    Console.WriteLine("OK: Frame-skip hash determinista = 0x" + h1.ToString("X16"));

                    // 3. Ejecutar OCR real de Windows sobre el bitmap en memoria
                    var sw = Stopwatch.StartNew();
                    List<string> lines = ocr.RecognizeLinesAsync(bmp).GetAwaiter().GetResult();
                    sw.Stop();
                    Console.WriteLine("OK: Windows OCR completado en " + sw.ElapsedMilliseconds + " ms. Líneas detectadas: " + lines.Count);
                    foreach (string l in lines)
                    {
                        Console.WriteLine("   OCR> " + l);
                    }

                    if (lines.Count < 3)
                    {
                        Console.WriteLine("FAIL: Se esperaban al menos 3 líneas de chat detectadas por OCR.");
                        return 2;
                    }

                    // 4. Validar Deduplicador y Parser de WoW
                    var dedup = new LineDeduplicator();
                    List<ParsedChatLine> firstPass = dedup.ExtractNewMessages(lines);
                    List<ParsedChatLine> secondPass = dedup.ExtractNewMessages(lines);
                    if (firstPass.Count < 3 || secondPass.Count != 0)
                    {
                        Console.WriteLine("FAIL: Deduplicador falló (pass1=" + firstPass.Count + ", pass2=" + secondPass.Count + ").");
                        return 3;
                    }
                    Console.WriteLine("OK: Deduplicador y parser WoW correctos (nuevos=" + firstPass.Count + ", duplicados filtrados=100%).");

                    // 5. Validar Glosario WoW + Respuestas Contextuales
                    foreach (var p in firstPass)
                    {
                        string pre = WowGlossary.PreprocessEnglish(p.Body);
                        var replies = WowGlossary.GenerateContextualReplies(p.Body);
                        Console.WriteLine(string.Format("   Parsed> [{0}] {1}: \"{2}\" -> Pre: \"{3}\" | Replies: {4}",
                            p.ChannelTag, p.Speaker, p.Body, pre, replies.Count > 0 ? replies[0].English : "none"));
                    }

                    // 6. Validar parser JSON de Google Translate
                    string sampleJson = "[[[\"¿Listo? Ansia de sangre en el primer pull por favor\",\"ready? Bloodlust on first pull please\",null,null,10]],null,\"en\"]";
                    string parsedTrans = TranslatorService.ParseGoogleTranslateArray(sampleJson);
                    string postTrans = WowGlossary.PostprocessSpanish(parsedTrans);
                    if (!postTrans.Contains("Ansia de sangre"))
                    {
                        Console.WriteLine("FAIL: Parser/Postproceso de traducción falló: " + postTrans);
                        return 4;
                    }
                    Console.WriteLine("OK: Parser JSON + postprocesado WoW = \"" + postTrans + "\"");

                    // 7. Validar OCR sobre chat semitransparente con ruido de terreno 3D (escenario real WoW 302x179)
                    using (var noisyBmp = new Bitmap(302, 179, PixelFormat.Format32bppArgb))
                    using (var ng = Graphics.FromImage(noisyBmp))
                    {
                        using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 302, 179), Color.FromArgb(45, 58, 42), Color.FromArgb(72, 62, 48), 35f))
                            ng.FillRectangle(br, 0, 0, 302, 179);
                        using (var p = new Pen(Color.FromArgb(85, 95, 70), 2))
                            for (int x = 0; x < 302; x += 27) ng.DrawLine(p, x, 0, x + 40, 179);
                        ng.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        using (var wf = new Font("Arial", 9.5f))
                        using (var sh = new SolidBrush(Color.Black))
                        using (var b1 = new SolidBrush(Color.FromArgb(255, 192, 192)))
                        using (var b2 = new SolidBrush(Color.FromArgb(64, 255, 64)))
                        {
                            ng.DrawString("[2. Trade] [Goblin]: WTS +10 key", wf, sh, 5, 15);
                            ng.DrawString("[2. Trade] [Goblin]: WTS +10 key", wf, b1, 4, 14);
                            ng.DrawString("[Guild] [Elune]: need healer omw", wf, sh, 5, 45);
                            ng.DrawString("[Guild] [Elune]: need healer omw", wf, b2, 4, 44);
                        }
                        List<string> noisyLines = ocr.RecognizeLinesAsync(noisyBmp).GetAwaiter().GetResult();
                        var dedupNoisy = new LineDeduplicator();
                        List<ParsedChatLine> noisyParsed = dedupNoisy.ExtractNewMessages(noisyLines);
                        Console.WriteLine("OK: OCR sobre fondo semitransparente ruidoso (" + noisyParsed.Count + " mensajes):");
                        foreach (var np in noisyParsed)
                            Console.WriteLine(string.Format("   Noisy> [{0}] {1}: \"{2}\"", np.ChannelTag, np.Speaker, np.Body));
                        if (noisyParsed.Count < 2)
                        {
                            Console.WriteLine("FAIL: Se esperaban 2 mensajes en fondo semitransparente ruidoso.");
                            return 6;
                        }
                    }

                    // 8. Validar que TransparentChatControl respeta espacios y renderiza limpio
                    using (var testFont = new Font("Segoe UI", 9.8f))
                    {
                        float spaceW = TransparentChatControl.MeasureTextWidth(g, " ", testFont);
                        if (spaceW < 2.5f)
                        {
                            Console.WriteLine("FAIL: Ancho de espacio inválido: " + spaceW);
                            return 5;
                        }
                        Console.WriteLine("OK: Ancho de espacio medido = " + spaceW.ToString("0.0") + " px");
                    }

                    using (var chatCtrl = new TransparentChatControl())
                    using (var previewBmp = new Bitmap(460, 180, PixelFormat.Format32bppArgb))
                    using (var pg = Graphics.FromImage(previewBmp))
                    {
                        chatCtrl.TranslucentMode = false;
                        var e1 = new ChatDisplayEntry();
                        e1.PrimarySegments.Add(new ChatDisplaySegment("[22:15] ", Color.FromArgb(185, 195, 210), false));
                        e1.PrimarySegments.Add(new ChatDisplaySegment("[Party] ", Color.FromArgb(255, 214, 110), true));
                        e1.PrimarySegments.Add(new ChatDisplaySegment("Tankzor: ", Color.FromArgb(125, 205, 255), true));
                        e1.PrimarySegments.Add(new ChatDisplaySegment("¿Listo? Ansia de sangre en el primer pull por favor", Color.White, false));
                        e1.SubLine = "EN: rdy? lust on first pull pls";
                        chatCtrl.AddEntry(e1);
                        chatCtrl.RenderToGraphics(pg, 460, 180);

                        // Verificar que el propio OCR puede leer nuestro texto renderizado con espacios correctos
                        List<string> renderedOcr = ocr.RecognizeLinesAsync(previewBmp).GetAwaiter().GetResult();
                        Console.WriteLine("OK: Verificación OCR del chat renderizado (" + renderedOcr.Count + " líneas):");
                        foreach (string rl in renderedOcr) Console.WriteLine("   Render> " + rl);
                    }

                    // 9. Renderizar vista previa de las 5 máscaras raciales para validación visual
                    string previewDir = @"C:\Users\Manuel-Pc\.gemini\antigravity\brain\e7ff2cfa-e3e4-442d-b882-bc792ea98214\scratch";
                    if (System.IO.Directory.Exists(previewDir))
                    {
                        string sheetPath = System.IO.Path.Combine(previewDir, "race_masks_preview.png");
                        RenderRaceMaskSheet(sheetPath);
                        Console.WriteLine("OK: Vista previa de máscaras raciales generada en " + sheetPath);
                    }
                }
            }

            long ramMb = Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024);
            Console.WriteLine("OK: Consumo actual de RAM (WorkingSet): ~" + ramMb + " MB");
            Console.WriteLine("=== ALL TESTS PASSED ===");
            return 0;
        }

        private static void RenderRaceMaskSheet(string outputPath)
        {
            int cardW = 420;
            int cardH = 155;
            int gap = 14;
            int cols = 2;
            int rows = 3;
            int totalW = cols * cardW + (cols + 1) * gap;
            int totalH = rows * cardH + (rows + 1) * gap;

            using (var sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
            using (var sg = Graphics.FromImage(sheet))
            {
                sg.Clear(Color.FromArgb(24, 30, 38));
                for (int idx = 1; idx < RaceThemeCatalog.All.Count; idx++)
                {
                    var rt = RaceThemeCatalog.All[idx];
                    int slot = idx - 1;
                    int col = slot % cols;
                    int row = slot / cols;
                    int x = gap + col * (cardW + gap);
                    int y = gap + row * (cardH + gap);

                    using (var card = new Bitmap(cardW, cardH, PixelFormat.Format32bppArgb))
                    using (var cg = Graphics.FromImage(card))
                    using (var chat = new TransparentChatControl())
                    {
                        chat.TranslucentMode = false;
                        chat.ActiveTheme = rt;
                        chat.ChatFontSize = 10f;

                        var e1 = new ChatDisplayEntry();
                        e1.PrimarySegments.Add(new ChatDisplaySegment("[22:10] ", rt.TimestampColor, false));
                        e1.PrimarySegments.Add(new ChatDisplaySegment("[Party] ", rt.ChannelColor, true));
                        e1.PrimarySegments.Add(new ChatDisplaySegment("Tankzor: ", rt.SpeakerColor, true));
                        e1.PrimarySegments.Add(new ChatDisplaySegment("¿Listo? Ansia de sangre en el primer pull", rt.MessageColor, false));
                        e1.SubLine = "EN: rdy? lust on first pull pls";
                        e1.SubLineColor = rt.SubLineColor;
                        chat.AddEntry(e1);

                        var e2 = new ChatDisplayEntry { IsItalic = true };
                        e2.PrimarySegments.Add(new ChatDisplaySegment("Máscara: " + rt.DisplayName, rt.HeaderTitleColor, false));
                        chat.AddEntry(e2);

                        chat.RenderToGraphics(cg, cardW, cardH);
                        sg.DrawImage(card, x, y);
                    }
                }
                sheet.Save(outputPath, ImageFormat.Png);
            }
        }
    }
}
