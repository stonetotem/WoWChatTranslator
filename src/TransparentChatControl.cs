using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Text;
using System.Windows.Forms;

namespace WowChatTranslator
{
    public class ChatDisplaySegment
    {
        public string Text { get; set; }
        public Color Color { get; set; }
        public bool Bold { get; set; }

        public ChatDisplaySegment(string text, Color color, bool bold)
        {
            Text = text ?? "";
            Color = color;
            Bold = bold;
        }
    }

    public class ChatDisplayEntry
    {
        public List<ChatDisplaySegment> PrimarySegments { get; set; }
        public string SubLine { get; set; }
        public Color SubLineColor { get; set; }
        public bool IsItalic { get; set; }

        public ChatDisplayEntry()
        {
            PrimarySegments = new List<ChatDisplaySegment>();
            SubLine = "";
            SubLineColor = Color.FromArgb(185, 195, 210);
        }
    }

    /// <summary>
    /// Control ultraligero que dibuja el historial del chat sobre fondo 100% translúcido (chroma-key)
    /// con contorno/sombra oscura estilo World of Warcraft para máxima legibilidad sobre el juego.
    /// </summary>
    public class TransparentChatControl : Control
    {
        public static readonly Color ChromaKeyColor = Color.FromArgb(1, 2, 3);
        private static readonly Color SolidDarkBg = Color.FromArgb(14, 17, 23);
        private static readonly Color OutlineColor = Color.FromArgb(14, 15, 19);

        // StringFormat tipográfico CON MeasureTrailingSpaces para respetar siempre todos los espacios entre palabras
        private static readonly StringFormat MeasureFormat = CreateMeasureFormat();

        private static StringFormat CreateMeasureFormat()
        {
            var sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return sf;
        }

        private readonly List<ChatDisplayEntry> _entries = new List<ChatDisplayEntry>();
        private const int MaxEntries = 100;

        private float _fontSize = 9.8f;
        private string _fontFamilyName = "Segoe UI";
        private bool _fontBold;
        private string _outlineStyle = "normal";
        private Color? _customMessageColor;
        private bool _translucent = true;
        private int _scrollOffsetLines;
        private int _topSafePadding = 10;
        private RaceThemeSpec _activeTheme = RaceThemeCatalog.All[0];
        private bool _headerVisible;

        public string ChatFontFamily
        {
            get { return _fontFamilyName; }
            set
            {
                _fontFamilyName = string.IsNullOrWhiteSpace(value) ? "Segoe UI" : value.Trim();
                Invalidate();
            }
        }

        public bool ChatFontBold
        {
            get { return _fontBold; }
            set
            {
                _fontBold = value;
                Invalidate();
            }
        }

        public string TextOutlineStyle
        {
            get { return _outlineStyle; }
            set
            {
                _outlineStyle = string.IsNullOrWhiteSpace(value) ? "normal" : value.Trim().ToLowerInvariant();
                Invalidate();
            }
        }

        public Color? CustomMessageColor
        {
            get { return _customMessageColor; }
            set
            {
                _customMessageColor = value;
                Invalidate();
            }
        }

        public RaceThemeSpec ActiveTheme
        {
            get { return _activeTheme; }
            set
            {
                _activeTheme = value ?? RaceThemeCatalog.All[0];
                Invalidate();
            }
        }

        public bool HeaderVisible
        {
            get { return _headerVisible; }
            set
            {
                if (_headerVisible != value)
                {
                    _headerVisible = value;
                    Invalidate();
                }
            }
        }

        public bool TranslucentMode
        {
            get { return _translucent; }
            set
            {
                _translucent = value;
                BackColor = value ? ChromaKeyColor : SolidDarkBg;
                Invalidate();
            }
        }

        public float ChatFontSize
        {
            get { return _fontSize; }
            set
            {
                _fontSize = Math.Max(8f, Math.Min(16f, value));
                Invalidate();
            }
        }

        public int TopSafePadding
        {
            get { return _topSafePadding; }
            set
            {
                _topSafePadding = Math.Max(4, value);
                Invalidate();
            }
        }

        public TransparentChatControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = ChromaKeyColor;
            TabStop = false;
        }

        public void AddEntry(ChatDisplayEntry entry)
        {
            if (entry == null) return;
            _entries.Add(entry);
            while (_entries.Count > MaxEntries)
            {
                _entries.RemoveAt(0);
            }
            _scrollOffsetLines = 0; // Auto-scroll al mensaje más reciente
            Invalidate();
        }

        public void ClearEntries()
        {
            _entries.Clear();
            _scrollOffsetLines = 0;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (e.Delta > 0)
            {
                _scrollOffsetLines += 2;
            }
            else if (e.Delta < 0)
            {
                _scrollOffsetLines = Math.Max(0, _scrollOffsetLines - 2);
            }
            Invalidate();
        }

        private class RenderedLine
        {
            public List<ChatDisplaySegment> Segments = new List<ChatDisplaySegment>();
            public bool IsSmall;
            public bool IsItalic;
            public int IndentX;

            public void AppendRun(string text, Color color, bool bold)
            {
                if (string.IsNullOrEmpty(text)) return;
                if (Segments.Count > 0)
                {
                    var last = Segments[Segments.Count - 1];
                    if (last.Color.ToArgb() == color.ToArgb() && last.Bold == bold)
                    {
                        last.Text += text;
                        return;
                    }
                }
                Segments.Add(new ChatDisplaySegment(text, color, bold));
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            RenderToGraphics(e.Graphics, Width, Height);
        }

        public void RenderToGraphics(Graphics g, int width, int height)
        {
            g.Clear(_translucent ? ChromaKeyColor : SolidDarkBg);

            if (width < 40 || height < 40) return;

            bool hasMask = (_activeTheme != null && _activeTheme.HasOrnamentalMask);
            int padX = hasMask ? 19 : 10;
            int maxWidth = Math.Max(60, width - padX * 2);

            if (_entries.Count > 0)
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                FontStyle baseStyle = _fontBold ? FontStyle.Bold : FontStyle.Regular;
                using (var regFont = CreateSafeFont(_fontFamilyName, _fontSize, baseStyle))
                using (var boldFont = CreateSafeFont(_fontFamilyName, _fontSize, FontStyle.Bold))
                using (var italicFont = CreateSafeFont(_fontFamilyName, Math.Max(8f, _fontSize - 1f), FontStyle.Italic))
                using (var smallFont = CreateSafeFont(_fontFamilyName, Math.Max(7.8f, _fontSize - 1.3f), FontStyle.Regular))
                {
                    var visualLines = BuildWrappedLines(g, maxWidth, regFont, boldFont, italicFont, smallFont);
                    if (visualLines.Count > 0)
                    {
                        int normalLineH = (int)Math.Ceiling(regFont.GetHeight(g)) + 3;
                        int smallLineH = (int)Math.Ceiling(smallFont.GetHeight(g)) + 2;

                        int maxScroll = Math.Max(0, visualLines.Count - 3);
                        if (_scrollOffsetLines > maxScroll) _scrollOffsetLines = maxScroll;

                        int endIdx = visualLines.Count - 1 - _scrollOffsetLines;
                        if (endIdx >= 0)
                        {
                            // Dibujar de abajo hacia arriba (estilo chat de WoW: los mensajes nuevos aparecen abajo)
                            int y = height - (hasMask ? 18 : 6);
                            int topLimit = hasMask ? Math.Max(_topSafePadding, 34) : _topSafePadding;

                            for (int i = endIdx; i >= 0; i--)
                            {
                                RenderedLine rl = visualLines[i];
                                int lineH = rl.IsSmall ? smallLineH : normalLineH;
                                y -= lineH;
                                if (y < topLimit) break;

                                float x = padX + rl.IndentX;
                                foreach (var seg in rl.Segments)
                                {
                                    Font f = rl.IsSmall
                                        ? smallFont
                                        : (rl.IsItalic ? italicFont : (seg.Bold ? boldFont : regFont));

                                    Color drawColor = (!rl.IsSmall && !rl.IsItalic && !seg.Bold && _customMessageColor.HasValue)
                                        ? _customMessageColor.Value
                                        : seg.Color;

                                    DrawOutlinedString(g, seg.Text, f, drawColor, x, y, _outlineStyle);
                                    x += MeasureTextWidth(g, seg.Text, f) + (seg.Bold ? 1.5f : 0f);
                                }
                            }
                        }
                    }
                }
            }

            // Dibujar la máscara ornamental racial en los bordes/esquinas (sin tapar el texto)
            if (hasMask)
            {
                RaceThemeCatalog.DrawRaceMaskOverlay(g, new Rectangle(0, 0, width, height), _activeTheme, _headerVisible);
            }
        }

        private List<RenderedLine> BuildWrappedLines(Graphics g, int maxWidth, Font regFont, Font boldFont, Font italicFont, Font smallFont)
        {
            var result = new List<RenderedLine>();

            foreach (var entry in _entries)
            {
                var currentLine = new RenderedLine { IsItalic = entry.IsItalic, IsSmall = false, IndentX = 0 };
                float currentWidth = 0f;

                foreach (var seg in entry.PrimarySegments)
                {
                    Font f = entry.IsItalic ? italicFont : (seg.Bold ? boldFont : regFont);
                    string[] tokens = SplitKeepingSpaces(seg.Text);

                    foreach (string tok in tokens)
                    {
                        if (tok.Length == 0) continue;
                        float w = MeasureTextWidth(g, tok, f);

                        if (currentWidth + w > maxWidth && currentLine.Segments.Count > 0)
                        {
                            // Si el token que desborda es solo un espacio, simplemente pasamos a la siguiente línea
                            if (tok.Trim().Length == 0)
                            {
                                result.Add(currentLine);
                                currentLine = new RenderedLine { IsItalic = entry.IsItalic, IsSmall = false, IndentX = 8 };
                                currentWidth = 8f;
                                continue;
                            }

                            result.Add(currentLine);
                            currentLine = new RenderedLine { IsItalic = entry.IsItalic, IsSmall = false, IndentX = 8 };
                            currentWidth = 8f;
                            string trimmed = tok.TrimStart();
                            if (trimmed.Length == 0) continue;
                            w = MeasureTextWidth(g, trimmed, f);
                            currentLine.AppendRun(trimmed, seg.Color, seg.Bold);
                            currentWidth += w;
                        }
                        else
                        {
                            currentLine.AppendRun(tok, seg.Color, seg.Bold);
                            currentWidth += w;
                        }
                    }
                }

                if (currentLine.Segments.Count > 0)
                {
                    result.Add(currentLine);
                }

                // Sublínea opcional (original EN)
                if (!string.IsNullOrWhiteSpace(entry.SubLine))
                {
                    string[] words = SplitKeepingSpaces(entry.SubLine);
                    var subLine = new RenderedLine { IsSmall = true, IndentX = 14 };
                    float subW = 14f;
                    foreach (string tok in words)
                    {
                        if (tok.Length == 0) continue;
                        float w = MeasureTextWidth(g, tok, smallFont);
                        if (subW + w > maxWidth && subLine.Segments.Count > 0)
                        {
                            if (tok.Trim().Length == 0)
                            {
                                result.Add(subLine);
                                subLine = new RenderedLine { IsSmall = true, IndentX = 14 };
                                subW = 14f;
                                continue;
                            }

                            result.Add(subLine);
                            subLine = new RenderedLine { IsSmall = true, IndentX = 14 };
                            subW = 14f;
                            string trimmed = tok.TrimStart();
                            if (trimmed.Length == 0) continue;
                            w = MeasureTextWidth(g, trimmed, smallFont);
                            subLine.AppendRun(trimmed, entry.SubLineColor, false);
                            subW += w;
                        }
                        else
                        {
                            subLine.AppendRun(tok, entry.SubLineColor, false);
                            subW += w;
                        }
                    }
                    if (subLine.Segments.Count > 0) result.Add(subLine);
                }
            }

            return result;
        }

        private static string[] SplitKeepingSpaces(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list.ToArray();

            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ')
                {
                    if (i > start) list.Add(text.Substring(start, i - start));
                    list.Add(" ");
                    start = i + 1;
                }
            }
            if (start < text.Length) list.Add(text.Substring(start));
            return list.ToArray();
        }

        public static float MeasureTextWidth(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float w = g.MeasureString(text, font, 4000, MeasureFormat).Width;
            if (text == " " && w < 2.5f)
            {
                w = Math.Max(3.5f, font.Size * 0.38f);
            }
            return w;
        }

        public static Font CreateSafeFont(string familyName, float size, FontStyle style)
        {
            try
            {
                return new Font(string.IsNullOrWhiteSpace(familyName) ? "Segoe UI" : familyName, size, style);
            }
            catch
            {
                try
                {
                    return new Font(string.IsNullOrWhiteSpace(familyName) ? "Segoe UI" : familyName, size, FontStyle.Regular);
                }
                catch
                {
                    return new Font("Segoe UI", size, style);
                }
            }
        }

        private static void DrawOutlinedString(Graphics g, string text, Font font, Color color, float x, float y, string outlineStyle)
        {
            using (var shadow = new SolidBrush(OutlineColor))
            using (var fg = new SolidBrush(color))
            {
                if (outlineStyle == "thick")
                {
                    // Contorno grueso 2px (estilo WeakAuras para máxima lectura sobre escenas brillantes)
                    g.DrawString(text, font, shadow, x - 2f, y, MeasureFormat);
                    g.DrawString(text, font, shadow, x + 2f, y, MeasureFormat);
                    g.DrawString(text, font, shadow, x, y - 2f, MeasureFormat);
                    g.DrawString(text, font, shadow, x, y + 2f, MeasureFormat);
                    g.DrawString(text, font, shadow, x - 1.5f, y - 1.5f, MeasureFormat);
                    g.DrawString(text, font, shadow, x + 1.5f, y - 1.5f, MeasureFormat);
                    g.DrawString(text, font, shadow, x - 1.5f, y + 1.5f, MeasureFormat);
                    g.DrawString(text, font, shadow, x + 1.5f, y + 1.5f, MeasureFormat);
                }
                else if (outlineStyle == "shadow")
                {
                    // Solo sombra proyectada suave
                    g.DrawString(text, font, shadow, x + 1.5f, y + 1.5f, MeasureFormat);
                }
                else if (outlineStyle != "none")
                {
                    // Contorno clásico 1px estilo WoW
                    g.DrawString(text, font, shadow, x - 1f, y, MeasureFormat);
                    g.DrawString(text, font, shadow, x + 1f, y, MeasureFormat);
                    g.DrawString(text, font, shadow, x, y - 1f, MeasureFormat);
                    g.DrawString(text, font, shadow, x, y + 1f, MeasureFormat);
                    g.DrawString(text, font, shadow, x + 1f, y + 1.5f, MeasureFormat);
                }

                g.DrawString(text, font, fg, x, y, MeasureFormat);
            }
        }
    }
}
