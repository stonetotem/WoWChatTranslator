using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WowChatTranslator
{
    public class SettingsForm : Form
    {
        private readonly AppConfig _config;
        private string _selectedColorHex;

        // Pestaña General
        private ComboBox _cmbProvider;
        private TextBox _txtApiKey;
        private TextBox _txtEndpoint;
        private TextBox _txtModel;
        private NumericUpDown _numPollMs;
        private CheckBox _chkGlossary;
        private CheckBox _chkShowOriginal;
        private CheckBox _chkClipboard;
        private CheckBox _chkHideFromStream;

        // Pestaña Apariencia y Letras
        private ComboBox _cmbRaceTheme;
        private ComboBox _cmbFontFamily;
        private NumericUpDown _numFontSize;
        private CheckBox _chkFontBold;
        private ComboBox _cmbOutlineStyle;
        private Button _btnPickColor;
        private Button _btnResetColor;
        private Panel _pnlColorSwatch;
        private TrackBar _trkOpacity;
        private Label _lblOpacityVal;
        private CheckBox _chkTranslucentChat;
        private CheckBox _chkAutoHideHeader;
        private TransparentChatControl _previewChat;

        private static readonly string[] FontChoices = new[]
        {
            "Segoe UI",
            "Verdana",
            "Tahoma",
            "Calibri",
            "Trebuchet MS",
            "Arial",
            "Georgia",
            "Palatino Linotype",
            "Cambria",
            "Consolas"
        };

        private static readonly string[] OutlineIds = new[] { "normal", "thick", "shadow", "none" };
        private static readonly string[] OutlineLabels = new[]
        {
            "Contorno clásico WoW (1 px)",
            "Contorno grueso (2 px, alta legibilidad)",
            "Sombra suave",
            "Sin contorno"
        };

        public SettingsForm(AppConfig config, string ocrLang, bool englishOcrAvailable)
        {
            _config = config;
            _selectedColorHex = _config.CustomMessageColorHex ?? "";

            Text = "Configuración — WoW Chat Translator";
            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) Icon = appIcon;
            }
            catch { }
            Size = new Size(496, 560);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(24, 27, 34);
            ForeColor = Color.FromArgb(232, 236, 242);
            Font = new Font("Segoe UI", 9f);

            var tabs = new TabControl
            {
                Location = new Point(12, 12),
                Size = new Size(456, 452)
            };

            var tabGeneral = new TabPage("General y OCR")
            {
                BackColor = Color.FromArgb(24, 27, 34),
                ForeColor = Color.FromArgb(232, 236, 242)
            };
            var tabStyle = new TabPage("Apariencia y Letras")
            {
                BackColor = Color.FromArgb(24, 27, 34),
                ForeColor = Color.FromArgb(232, 236, 242)
            };

            BuildGeneralTab(tabGeneral, ocrLang, englishOcrAvailable);
            BuildAppearanceTab(tabStyle);

            tabs.TabPages.Add(tabGeneral);
            tabs.TabPages.Add(tabStyle);
            Controls.Add(tabs);

            var lblHotkeys = new Label
            {
                Text = "Atajos: Ctrl+Shift+L (Lock) | P (Pausa) | H (Ocultar) | R (Escribir) | S (Discord)",
                Location = new Point(14, 470),
                Size = new Size(454, 18),
                ForeColor = Color.FromArgb(145, 165, 195),
                Font = new Font("Segoe UI", 7.8f)
            };
            Controls.Add(lblHotkeys);

            var btnSave = new Button
            {
                Text = "Guardar",
                Location = new Point(296, 492),
                Size = new Size(84, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 120, 210),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += OnSaveClick;

            var btnCancel = new Button
            {
                Text = "Cancelar",
                Location = new Point(386, 492),
                Size = new Size(82, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 60, 72),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(btnSave);
            Controls.Add(btnCancel);

            UpdateFieldVisibility();
            UpdatePreview();
        }

        private void BuildGeneralTab(TabPage page, string ocrLang, bool englishOcrAvailable)
        {
            int y = 14;

            string ocrNotice = englishOcrAvailable
                ? string.Format("Motor OCR nativo Windows activo: {0} (Óptimo para inglés)", ocrLang)
                : string.Format("Motor OCR nativo Windows activo: {0} (Opcional: añade Inglés en Windows para máxima precisión)", ocrLang);

            page.Controls.Add(new Label
            {
                Text = ocrNotice,
                Location = new Point(12, y),
                Size = new Size(422, 34),
                ForeColor = englishOcrAvailable ? Color.FromArgb(120, 220, 150) : Color.FromArgb(235, 198, 110)
            });
            y += 42;

            AddLabel(page, "Motor de traducción:", 12, y);
            _cmbProvider = new ComboBox
            {
                Location = new Point(158, y - 3),
                Width = 274,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(36, 40, 50),
                ForeColor = Color.White
            };
            _cmbProvider.Items.Add("Gratuito (Sin API Key + Glosario WoW)");
            _cmbProvider.Items.Add("Gemini API (IA + Respuestas inteligentes)");
            _cmbProvider.Items.Add("Ollama local / OpenAI compatible");
            _cmbProvider.SelectedIndex = ProviderToIndex(_config.TranslationProvider);
            _cmbProvider.SelectedIndexChanged += (s, e) => UpdateFieldVisibility();
            page.Controls.Add(_cmbProvider);
            y += 34;

            AddLabel(page, "API Key (si aplica):", 12, y);
            _txtApiKey = MakeTextBox(_config.ApiKey, 158, y - 3, 274);
            _txtApiKey.UseSystemPasswordChar = true;
            page.Controls.Add(_txtApiKey);
            y += 32;

            AddLabel(page, "Endpoint (Ollama/API):", 12, y);
            _txtEndpoint = MakeTextBox(_config.CustomEndpoint, 158, y - 3, 274);
            page.Controls.Add(_txtEndpoint);
            y += 32;

            AddLabel(page, "Modelo:", 12, y);
            _txtModel = MakeTextBox(_config.CustomModel, 158, y - 3, 274);
            page.Controls.Add(_txtModel);
            y += 38;

            AddLabel(page, "Intervalo OCR (ms):", 12, y);
            _numPollMs = new NumericUpDown
            {
                Location = new Point(158, y - 3),
                Width = 86,
                Minimum = 400,
                Maximum = 3000,
                Increment = 100,
                Value = Math.Max(400, Math.Min(3000, _config.PollIntervalMs)),
                BackColor = Color.FromArgb(36, 40, 50),
                ForeColor = Color.White
            };
            page.Controls.Add(_numPollMs);
            page.Controls.Add(new Label
            {
                Text = "(900 ms recomendado = <1% CPU)",
                Location = new Point(250, y),
                AutoSize = true,
                ForeColor = Color.FromArgb(150, 160, 175)
            });
            y += 40;

            _chkGlossary = new CheckBox
            {
                Text = "Usar glosario inteligente de jerga WoW (LFM, Lust, Wipe, Kick...)",
                Location = new Point(12, y),
                AutoSize = true,
                Checked = _config.UseWowGlossary
            };
            page.Controls.Add(_chkGlossary);
            y += 28;

            _chkShowOriginal = new CheckBox
            {
                Text = "Mostrar también el mensaje original en inglés",
                Location = new Point(12, y),
                AutoSize = true,
                Checked = _config.ShowOriginalText
            };
            page.Controls.Add(_chkShowOriginal);
            y += 28;

            _chkClipboard = new CheckBox
            {
                Text = "Traducir también textos copiados manualmente (Ctrl+C)",
                Location = new Point(12, y),
                AutoSize = true,
                Checked = _config.WatchClipboard
            };
            page.Controls.Add(_chkClipboard);
            y += 28;

            _chkHideFromStream = new CheckBox
            {
                Text = "Ocultar overlay en transmisiones (Discord / OBS / capturas)",
                Location = new Point(12, y),
                AutoSize = true,
                Checked = _config.HideFromStream
            };
            page.Controls.Add(_chkHideFromStream);
        }

        private void BuildAppearanceTab(TabPage page)
        {
            int y = 14;

            AddLabel(page, "Máscara de raza:", 12, y);
            _cmbRaceTheme = new ComboBox
            {
                Location = new Point(142, y - 3),
                Width = 290,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(36, 40, 50),
                ForeColor = Color.White
            };
            int selectedThemeIdx = 0;
            for (int i = 0; i < RaceThemeCatalog.All.Count; i++)
            {
                var rt = RaceThemeCatalog.All[i];
                _cmbRaceTheme.Items.Add(rt.DisplayName);
                if (string.Equals(rt.Id, _config.RaceTheme, StringComparison.OrdinalIgnoreCase)) selectedThemeIdx = i;
            }
            _cmbRaceTheme.SelectedIndex = selectedThemeIdx;
            _cmbRaceTheme.SelectedIndexChanged += (s, e) => UpdatePreview();
            page.Controls.Add(_cmbRaceTheme);
            y += 32;

            AddLabel(page, "Tipografía:", 12, y);
            _cmbFontFamily = new ComboBox
            {
                Location = new Point(142, y - 3),
                Width = 290,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(36, 40, 50),
                ForeColor = Color.White
            };
            int fontIdx = 0;
            string currentFam = string.IsNullOrWhiteSpace(_config.FontFamilyName) ? "Segoe UI" : _config.FontFamilyName.Trim();
            for (int i = 0; i < FontChoices.Length; i++)
            {
                _cmbFontFamily.Items.Add(FontChoices[i]);
                if (string.Equals(FontChoices[i], currentFam, StringComparison.OrdinalIgnoreCase)) fontIdx = i;
            }
            _cmbFontFamily.SelectedIndex = fontIdx;
            _cmbFontFamily.SelectedIndexChanged += (s, e) => UpdatePreview();
            page.Controls.Add(_cmbFontFamily);
            y += 32;

            AddLabel(page, "Tamaño y peso:", 12, y);
            _numFontSize = new NumericUpDown
            {
                Location = new Point(142, y - 3),
                Width = 72,
                DecimalPlaces = 1,
                Increment = 0.5M,
                Minimum = 8,
                Maximum = 18,
                Value = (decimal)Math.Max(8f, Math.Min(18f, _config.FontSize)),
                BackColor = Color.FromArgb(36, 40, 50),
                ForeColor = Color.White
            };
            _numFontSize.ValueChanged += (s, e) => UpdatePreview();
            page.Controls.Add(_numFontSize);

            _chkFontBold = new CheckBox
            {
                Text = "Texto en Negrita",
                Location = new Point(226, y - 1),
                AutoSize = true,
                Checked = _config.FontBold
            };
            _chkFontBold.CheckedChanged += (s, e) => UpdatePreview();
            page.Controls.Add(_chkFontBold);
            y += 32;

            AddLabel(page, "Contorno de letra:", 12, y);
            _cmbOutlineStyle = new ComboBox
            {
                Location = new Point(142, y - 3),
                Width = 290,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(36, 40, 50),
                ForeColor = Color.White
            };
            int outlineIdx = 0;
            for (int i = 0; i < OutlineLabels.Length; i++)
            {
                _cmbOutlineStyle.Items.Add(OutlineLabels[i]);
                if (string.Equals(OutlineIds[i], _config.TextOutlineStyle, StringComparison.OrdinalIgnoreCase)) outlineIdx = i;
            }
            _cmbOutlineStyle.SelectedIndex = outlineIdx;
            _cmbOutlineStyle.SelectedIndexChanged += (s, e) => UpdatePreview();
            page.Controls.Add(_cmbOutlineStyle);
            y += 32;

            AddLabel(page, "Color del texto:", 12, y);
            _pnlColorSwatch = new Panel
            {
                Location = new Point(142, y - 2),
                Size = new Size(26, 22),
                BorderStyle = BorderStyle.FixedSingle
            };
            page.Controls.Add(_pnlColorSwatch);

            _btnPickColor = new Button
            {
                Text = "Elegir color...",
                Location = new Point(176, y - 3),
                Size = new Size(106, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 54, 68),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnPickColor.FlatAppearance.BorderSize = 0;
            _btnPickColor.Click += OnPickColorClick;
            page.Controls.Add(_btnPickColor);

            _btnResetColor = new Button
            {
                Text = "Automático (Raza)",
                Location = new Point(288, y - 3),
                Size = new Size(144, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 46, 58),
                ForeColor = Color.FromArgb(200, 212, 228),
                Cursor = Cursors.Hand
            };
            _btnResetColor.FlatAppearance.BorderSize = 0;
            _btnResetColor.Click += (s, e) =>
            {
                _selectedColorHex = "";
                UpdatePreview();
            };
            page.Controls.Add(_btnResetColor);
            y += 34;

            AddLabel(page, "Opacidad:", 12, y);
            _trkOpacity = new TrackBar
            {
                Location = new Point(138, y - 6),
                Width = 242,
                Minimum = 40,
                Maximum = 100,
                TickFrequency = 10,
                Value = Math.Max(40, Math.Min(100, (int)(_config.OverlayOpacity * 100)))
            };
            _lblOpacityVal = new Label
            {
                Text = _trkOpacity.Value + "%",
                Location = new Point(386, y),
                AutoSize = true
            };
            _trkOpacity.ValueChanged += (s, e) => _lblOpacityVal.Text = _trkOpacity.Value + "%";
            page.Controls.Add(_trkOpacity);
            page.Controls.Add(_lblOpacityVal);
            y += 38;

            _chkTranslucentChat = new CheckBox
            {
                Text = "Ventana de chat 100% translúcida",
                Location = new Point(12, y),
                AutoSize = true,
                Checked = _config.TranslucentChat
            };
            page.Controls.Add(_chkTranslucentChat);

            _chkAutoHideHeader = new CheckBox
            {
                Text = "Auto-ocultar barra superior",
                Location = new Point(242, y),
                AutoSize = true,
                Checked = _config.AutoHideHeader
            };
            page.Controls.Add(_chkAutoHideHeader);
            y += 28;

            // Vista previa en vivo con nuestro renderizador real
            _previewChat = new TransparentChatControl
            {
                Location = new Point(12, y),
                Size = new Size(420, 126),
                TranslucentMode = false
            };
            page.Controls.Add(_previewChat);
        }

        private void OnPickColorClick(object sender, EventArgs e)
        {
            using (var dlg = new ColorDialog())
            {
                dlg.FullOpen = true;
                Color? current = AppConfig.TryParseHexColor(_selectedColorHex);
                dlg.Color = current ?? Color.White;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedColorHex = AppConfig.ColorToHex(dlg.Color);
                    UpdatePreview();
                }
            }
        }

        private void UpdatePreview()
        {
            if (_previewChat == null) return;

            int tIdx = Math.Max(0, Math.Min(RaceThemeCatalog.All.Count - 1, _cmbRaceTheme.SelectedIndex));
            RaceThemeSpec rt = RaceThemeCatalog.All[tIdx];
            string fam = _cmbFontFamily.SelectedItem as string ?? "Segoe UI";
            float sz = (float)_numFontSize.Value;
            string outline = (_cmbOutlineStyle.SelectedIndex >= 0 && _cmbOutlineStyle.SelectedIndex < OutlineIds.Length)
                ? OutlineIds[_cmbOutlineStyle.SelectedIndex]
                : "normal";
            Color? customCol = AppConfig.TryParseHexColor(_selectedColorHex);

            _pnlColorSwatch.BackColor = customCol ?? rt.MessageColor;
            _btnResetColor.Enabled = customCol.HasValue;

            _previewChat.ActiveTheme = rt;
            _previewChat.ChatFontFamily = fam;
            _previewChat.ChatFontSize = sz;
            _previewChat.ChatFontBold = _chkFontBold.Checked;
            _previewChat.TextOutlineStyle = outline;
            _previewChat.CustomMessageColor = customCol;

            _previewChat.ClearEntries();
            var e1 = new ChatDisplayEntry();
            e1.PrimarySegments.Add(new ChatDisplaySegment("[22:15] ", rt.TimestampColor, false));
            e1.PrimarySegments.Add(new ChatDisplaySegment("[Party] ", rt.ChannelColor, true));
            e1.PrimarySegments.Add(new ChatDisplaySegment("Tankzor: ", rt.SpeakerColor, true));
            e1.PrimarySegments.Add(new ChatDisplaySegment("¿Listo? Ansia de sangre en el primer pull", rt.MessageColor, false));
            e1.SubLine = "EN: rdy? lust on first pull pls";
            e1.SubLineColor = rt.SubLineColor;
            _previewChat.AddEntry(e1);
        }

        private static void AddLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true });
        }

        private static TextBox MakeTextBox(string val, int x, int y, int width)
        {
            return new TextBox
            {
                Text = val ?? "",
                Location = new Point(x, y),
                Width = width,
                BackColor = Color.FromArgb(36, 40, 50),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static int ProviderToIndex(string p)
        {
            if (string.Equals(p, "gemini", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(p, "openai_compatible", StringComparison.OrdinalIgnoreCase)) return 2;
            return 0;
        }

        private static string IndexToProvider(int idx)
        {
            if (idx == 1) return "gemini";
            if (idx == 2) return "openai_compatible";
            return "free";
        }

        private void UpdateFieldVisibility()
        {
            int idx = _cmbProvider.SelectedIndex;
            _txtApiKey.Enabled = (idx == 1 || idx == 2);
            _txtEndpoint.Enabled = (idx == 2);
            _txtModel.Enabled = (idx == 1 || idx == 2);

            if (idx == 1 && (string.IsNullOrWhiteSpace(_txtModel.Text) || _txtModel.Text.Contains("llama")))
            {
                _txtModel.Text = "gemini-2.5-flash";
            }
            else if (idx == 2 && (string.IsNullOrWhiteSpace(_txtModel.Text) || _txtModel.Text.Contains("gemini")))
            {
                _txtModel.Text = "llama3.2:3b";
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            _config.TranslationProvider = IndexToProvider(_cmbProvider.SelectedIndex);
            _config.ApiKey = _txtApiKey.Text.Trim();
            _config.CustomEndpoint = _txtEndpoint.Text.Trim();
            _config.CustomModel = _txtModel.Text.Trim();
            _config.PollIntervalMs = (int)_numPollMs.Value;
            _config.OverlayOpacity = _trkOpacity.Value / 100.0;
            _config.FontSize = (float)_numFontSize.Value;
            _config.FontFamilyName = _cmbFontFamily.SelectedItem as string ?? "Segoe UI";
            _config.FontBold = _chkFontBold.Checked;
            _config.TextOutlineStyle = (_cmbOutlineStyle.SelectedIndex >= 0 && _cmbOutlineStyle.SelectedIndex < OutlineIds.Length)
                ? OutlineIds[_cmbOutlineStyle.SelectedIndex]
                : "normal";
            _config.CustomMessageColorHex = _selectedColorHex ?? "";
            _config.UseWowGlossary = _chkGlossary.Checked;
            _config.ShowOriginalText = _chkShowOriginal.Checked;
            _config.WatchClipboard = _chkClipboard.Checked;
            _config.TranslucentChat = _chkTranslucentChat.Checked;
            _config.AutoHideHeader = _chkAutoHideHeader.Checked;
            _config.HideFromStream = _chkHideFromStream.Checked;
            if (_cmbRaceTheme.SelectedIndex >= 0 && _cmbRaceTheme.SelectedIndex < RaceThemeCatalog.All.Count)
            {
                _config.RaceTheme = RaceThemeCatalog.All[_cmbRaceTheme.SelectedIndex].Id;
            }

            _config.Save();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
