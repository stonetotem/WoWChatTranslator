using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WowChatTranslator
{
    public class OverlayForm : Form
    {
        // Win32 para ventana arrastrable, click-through y atajos globales
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_LAYERED = 0x80000;
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WM_HOTKEY = 0x0312;
        private const int WM_NCHITTEST = 0x0084;
        private const int HTBOTTOMRIGHT = 17;

        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const int HOTKEY_LOCK = 9001;
        private const int HOTKEY_PAUSE = 9002;
        private const int HOTKEY_HIDE = 9003;
        private const int HOTKEY_REPLY = 9004;
        private const int HOTKEY_STREAM = 9005;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        private const uint WDA_NONE = 0x00000000;
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

        private readonly AppConfig _config;
        private readonly ScreenOcrEngine _ocr;
        private readonly LineDeduplicator _dedup;
        private readonly TranslatorService _translator;

        private readonly Timer _pollTimer;
        private readonly Timer _clipboardTimer;
        private readonly Timer _hoverTimer;

        private bool _isCapturing;
        private bool _isTickBusy;
        private bool _isClickThrough;
        private bool _isDialogOpen;
        private bool _isMenuOpen;
        private bool _isCornerHovered;
        private bool _isInputHovered;
        private bool _isReplyBoxActive;
        private bool _isChatCollapsed;
        private int _expandedWidth = 460;
        private int _expandedHeight = 360;
        private int _unreadWhileCollapsed;
        private RaceThemeSpec _activeTheme = RaceThemeCatalog.All[0];
        private List<SuggestedReply> _lastReplies = new List<SuggestedReply>();
        private string _lastClipboardSeen = "";
        private string _lastCopiedByApp = "";
        private int _demoIndex;

        private DateTime _lastHeaderHoverUtc = DateTime.MinValue;
        private DateTime _lastInputHoverUtc = DateTime.MinValue;
        private DateTime _forceHeaderUntilUtc = DateTime.UtcNow.AddSeconds(4.0);
        private DateTime _statusVisibleUntilUtc = DateTime.UtcNow.AddSeconds(5.0);

        // Controles UI
        private Panel _headerPanel;
        private Label _lblStatusDot;
        private Label _lblTitle;
        private Button _btnCollapseChat;
        private Button _btnRestoreChat;
        private Button _btnSelectArea;
        private Button _btnToggleCapture;
        private Button _btnLock;
        private Button _btnStreamVis;
        private Button _btnRaceMask;
        private Button _btnDemo;
        private Button _btnClear;
        private Button _btnSettings;
        private Button _btnClose;
        private ContextMenuStrip _raceMenu;

        private TransparentChatControl _chatFeed;
        private FlowLayoutPanel _repliesPanel;
        private Panel _inputPanel;
        private Button _btnStartTyping;
        private TextBox _txtReplyEs;
        private Button _btnTranslateReply;
        private Label _lblStatusBar;
        private ToolTip _toolTip;

        private static readonly string[] DemoMessages = new[]
        {
            "[Party] [Tankzor]: rdy? gonna pull big, lust on first pack pls",
            "[Party] [Healbot]: 1 sec oom, drinking mana",
            "[Party] [Shadowx]: mb forgot to kick the cast, sry!",
            "[Party] [Tankzor]: np all good, need summon for mage pls",
            "[Party] [Healbot]: gg ty all! great run"
        };

        public OverlayForm()
        {
            _config = AppConfig.Load();
            _ocr = new ScreenOcrEngine();
            _dedup = new LineDeduplicator(80);
            _translator = new TranslatorService();

            _pollTimer = new Timer();
            _pollTimer.Interval = Math.Max(400, _config.PollIntervalMs);
            _pollTimer.Tick += OnPollTick;

            _clipboardTimer = new Timer();
            _clipboardTimer.Interval = 700;
            _clipboardTimer.Tick += OnClipboardTick;

            _hoverTimer = new Timer();
            _hoverTimer.Interval = 90;
            _hoverTimer.Tick += OnHoverTick;

            InitializeUi();
            ApplyConfigToUi();
            AppendWelcomeGuide();

            _hoverTimer.Start();
        }

        private void InitializeUi()
        {
            Text = "WoW Chat Translator";
            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) Icon = appIcon;
            }
            catch { }
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(_config.OverlayX, _config.OverlayY);
            Size = new Size(Math.Max(460, _config.OverlayWidth), Math.Max(260, _config.OverlayHeight));
            MinimumSize = new Size(460, 260);
            _expandedWidth = Size.Width;
            _expandedHeight = Size.Height;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = TransparentChatControl.ChromaKeyColor;
            ForeColor = Color.FromArgb(232, 236, 242);
            Font = new Font("Segoe UI", 9f);
            Padding = new Padding(1);

            _toolTip = new ToolTip { InitialDelay = 200, AutoPopDelay = 6000 };

            // --- STATUS BAR (BOTTOM) ---
            _lblStatusBar = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 20,
                BackColor = Color.FromArgb(20, 24, 32),
                ForeColor = Color.FromArgb(165, 180, 200),
                Font = new Font("Segoe UI", 7.8f),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 18, 0),
                Text = "Listo. Pasa el mouse por la parte superior para ver los controles."
            };

            // --- REVERSE TRANSLATION INPUT (ES -> EN): 100% TRANSPARENTE HASTA QUE EMPIECES A ESCRIBIR ---
            _inputPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                BackColor = TransparentChatControl.ChromaKeyColor,
                Padding = new Padding(6, 4, 6, 4)
            };
            _inputPanel.Paint += OnInputPanelPaint;

            _btnTranslateReply = new Button
            {
                Dock = DockStyle.Right,
                Width = 64,
                Text = "EN 📋",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 108, 190),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnTranslateReply.FlatAppearance.BorderSize = 0;
            _toolTip.SetToolTip(_btnTranslateReply, "Traducir tu respuesta al inglés y copiar al portapapeles (Ctrl+V en WoW)");
            _btnTranslateReply.Click += async (s, e) => await TranslateUserReplyAsync();

            _txtReplyEs = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = TransparentChatControl.ChromaKeyColor,
                ForeColor = Color.FromArgb(245, 248, 255),
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.2f),
                Visible = false
            };
            _txtReplyEs.TextChanged += (s, e) => UpdateInputBarAppearance();
            _txtReplyEs.GotFocus += (s, e) =>
            {
                _isReplyBoxActive = true;
                UpdateInputBarAppearance();
            };
            _txtReplyEs.LostFocus += (s, e) =>
            {
                if (_txtReplyEs.Text.Length == 0)
                {
                    _isReplyBoxActive = false;
                }
                UpdateInputBarAppearance();
            };
            _txtReplyEs.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await TranslateUserReplyAsync();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    _txtReplyEs.Clear();
                    _isReplyBoxActive = false;
                    ActiveControl = null;
                    UpdateInputBarAppearance();
                }
            };
            _toolTip.SetToolTip(_txtReplyEs, "Empieza a escribir en español y presiona Enter -> traduce a inglés y copia al portapapeles (ESC cancela)");

            _btnStartTyping = new Button
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Text = "✎ Escribir en español... (Ctrl+Shift+R)",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(22, 27, 38),
                ForeColor = Color.FromArgb(195, 210, 232),
                Font = new Font("Segoe UI", 8.2f),
                Padding = new Padding(6, 0, 6, 0),
                Cursor = Cursors.IBeam,
                TabStop = false,
                Visible = false
            };
            _btnStartTyping.FlatAppearance.BorderColor = Color.FromArgb(78, 98, 130);
            _btnStartTyping.FlatAppearance.BorderSize = 1;
            _btnStartTyping.FlatAppearance.MouseOverBackColor = Color.FromArgb(32, 40, 56);
            _btnStartTyping.Click += (s, e) => ActivateReplyInput();

            _inputPanel.Controls.Add(_txtReplyEs);
            _inputPanel.Controls.Add(_btnTranslateReply);
            _inputPanel.Controls.Add(_btnStartTyping);

            // --- QUICK REPLIES BAR ---
            _repliesPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                BackColor = TransparentChatControl.ChromaKeyColor,
                Padding = new Padding(6, 4, 6, 2),
                WrapContents = false,
                AutoScroll = false
            };

            // --- CHAT FEED (TRANSLÚCIDO CON TEXTO CONTORNEADO) ---
            _chatFeed = new TransparentChatControl
            {
                Dock = DockStyle.Fill,
                TopSafePadding = 10
            };

            // --- FLOATING HEADER (SE OCULTA Y APARECE AL PASAR EL MOUSE SIN MOVER EL CHAT) ---
            _headerPanel = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(ClientSize.Width - 2, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(24, 29, 39),
                Padding = new Padding(6, 4, 4, 4)
            };
            _headerPanel.MouseDown += OnHeaderMouseDown;

            _lblStatusDot = new Label
            {
                Text = "●",
                ForeColor = Color.FromArgb(235, 185, 65),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(6, 6)
            };
            _lblStatusDot.MouseDown += OnHeaderMouseDown;

            _lblTitle = new Label
            {
                Text = "WoW Chat Translator",
                ForeColor = Color.FromArgb(235, 206, 130),
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(22, 8)
            };
            _lblTitle.MouseDown += OnHeaderMouseDown;

            var btnBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            _btnCollapseChat = MakeHeaderButton("▲", "Ocultar / Mostrar ventana de chat", 26);
            _btnCollapseChat.Click += (s, e) => ToggleChatCollapsed();

            _btnSelectArea = MakeHeaderButton("Área", "Seleccionar la caja de chat de WoW en pantalla", 42);
            _btnSelectArea.Click += OnSelectAreaClick;

            _btnToggleCapture = MakeHeaderButton("▶", "Iniciar / Pausar lectura OCR en tiempo real (Ctrl+Shift+P)", 26);
            _btnToggleCapture.ForeColor = Color.FromArgb(115, 230, 145);
            _btnToggleCapture.Click += (s, e) => ToggleCapture();

            _btnLock = MakeHeaderButton("🔓", "Bloquear overlay en modo Click-Through (Ctrl+Shift+L)", 26);
            _btnLock.Click += (s, e) => SetClickThrough(!_isClickThrough);

            _btnStreamVis = MakeHeaderButton("🎥", "Visibilidad en transmisión Discord/OBS (Ctrl+Shift+S)", 26);
            _btnStreamVis.Click += (s, e) => ToggleStreamVisibility();

            _btnRaceMask = MakeHeaderButton("🎭", "Elegir máscara visual por raza (Tauren, Orco, No-muerto, Cielonato, Troll)", 26);
            _btnRaceMask.Click += OnRaceMaskClick;

            _btnDemo = MakeHeaderButton("Test", "Probar traducción y respuestas con un mensaje de WoW simulado", 36);
            _btnDemo.Click += OnDemoClick;

            _btnClear = MakeHeaderButton("⌫", "Limpiar historial del chat", 24);
            _btnClear.Click += OnClearClick;

            _btnSettings = MakeHeaderButton("⚙", "Configuración (API, OCR, transparencia)", 26);
            _btnSettings.Click += OnSettingsClick;

            _btnClose = MakeHeaderButton("✕", "Cerrar aplicación", 24);
            _btnClose.ForeColor = Color.FromArgb(235, 110, 110);
            _btnClose.Click += (s, e) => Close();

            btnBar.Controls.Add(_btnCollapseChat);
            btnBar.Controls.Add(_btnSelectArea);
            btnBar.Controls.Add(_btnToggleCapture);
            btnBar.Controls.Add(_btnLock);
            btnBar.Controls.Add(_btnStreamVis);
            btnBar.Controls.Add(_btnRaceMask);
            btnBar.Controls.Add(_btnDemo);
            btnBar.Controls.Add(_btnClear);
            btnBar.Controls.Add(_btnSettings);
            btnBar.Controls.Add(_btnClose);

            BuildRaceContextMenu();

            _headerPanel.Controls.Add(btnBar);
            _headerPanel.Controls.Add(_lblTitle);
            _headerPanel.Controls.Add(_lblStatusDot);

            // Botón mínimo flotante (único elemento visible cuando el chat y la barra superior están ocultos)
            _btnRestoreChat = new Button
            {
                Location = new Point(2, 2),
                Size = new Size(48, 26),
                Text = "💬▼",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(24, 29, 39),
                ForeColor = Color.FromArgb(235, 206, 130),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false,
                Visible = false
            };
            _btnRestoreChat.FlatAppearance.BorderSize = 1;
            _btnRestoreChat.FlatAppearance.BorderColor = Color.FromArgb(145, 120, 68);
            _toolTip.SetToolTip(_btnRestoreChat, "Mostrar chat (clic derecho y arrastrar para mover el botón)");
            _btnRestoreChat.Click += (s, e) => SetChatCollapsed(false);
            _btnRestoreChat.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    ReleaseCapture();
                    SendMessage(Handle, 0xA1, 0x2, 0);
                }
            };

            // Agregar controles en orden Dock + header flotante encima
            Controls.Add(_chatFeed);
            Controls.Add(_repliesPanel);
            Controls.Add(_inputPanel);
            Controls.Add(_lblStatusBar);
            Controls.Add(_headerPanel);
            Controls.Add(_btnRestoreChat);
            _headerPanel.BringToFront();

            UpdateQuickReplies(new List<SuggestedReply>
            {
                new SuggestedReply("Yes, ready!", "Sí, ¡listo!"),
                new SuggestedReply("1 sec pls", "1 seg por favor"),
                new SuggestedReply("Omw!", "¡En camino!")
            });
        }

        private Button MakeHeaderButton(string text, string tip, int width)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = 24,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(35, 42, 56),
                ForeColor = Color.FromArgb(225, 230, 240),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Margin = new Padding(2, 1, 0, 0),
                Padding = new Padding(0),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 62, 82);
            _toolTip.SetToolTip(btn, tip);
            return btn;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyStreamVisibility();
            RegisterHotKey(Handle, HOTKEY_LOCK, MOD_CONTROL | MOD_SHIFT, (uint)Keys.L);
            RegisterHotKey(Handle, HOTKEY_PAUSE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.P);
            RegisterHotKey(Handle, HOTKEY_HIDE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.H);
            RegisterHotKey(Handle, HOTKEY_REPLY, MOD_CONTROL | MOD_SHIFT, (uint)Keys.R);
            RegisterHotKey(Handle, HOTKEY_STREAM, MOD_CONTROL | MOD_SHIFT, (uint)Keys.S);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _pollTimer.Stop();
            _clipboardTimer.Stop();
            _hoverTimer.Stop();

            UnregisterHotKey(Handle, HOTKEY_LOCK);
            UnregisterHotKey(Handle, HOTKEY_PAUSE);
            UnregisterHotKey(Handle, HOTKEY_HIDE);
            UnregisterHotKey(Handle, HOTKEY_REPLY);
            UnregisterHotKey(Handle, HOTKEY_STREAM);

            _config.OverlayX = Location.X;
            _config.OverlayY = Location.Y;
            _config.OverlayWidth = _isChatCollapsed ? _expandedWidth : Size.Width;
            _config.OverlayHeight = _isChatCollapsed ? _expandedHeight : Size.Height;
            _config.Save();

            _ocr.Dispose();
            _translator.Dispose();
            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_headerPanel != null)
            {
                _headerPanel.Width = Math.Max(200, ClientSize.Width - 2);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_isChatCollapsed) return;

            bool showChrome = !_config.TranslucentChat || _headerPanel.Visible || _isCornerHovered;
            if (!showChrome) return;

            // Borde sutil visible solo al interactuar con la barra superior o en modo opaco
            Color borderColor = _isClickThrough
                ? Color.FromArgb(75, 165, 255)
                : Color.FromArgb(145, 120, 68);

            using (var pen = new Pen(borderColor, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            if (!_isClickThrough)
            {
                using (var gripBg = new SolidBrush(Color.FromArgb(24, 29, 39)))
                using (var gripPen = new Pen(Color.FromArgb(170, 185, 210), 1.5f))
                {
                    e.Graphics.FillRectangle(gripBg, Width - 16, Height - 16, 15, 15);
                    e.Graphics.DrawLine(gripPen, Width - 12, Height - 3, Width - 3, Height - 12);
                    e.Graphics.DrawLine(gripPen, Width - 7, Height - 3, Width - 3, Height - 7);
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_LOCK) SetClickThrough(!_isClickThrough);
                else if (id == HOTKEY_PAUSE) ToggleCapture();
                else if (id == HOTKEY_HIDE) Visible = !Visible;
                else if (id == HOTKEY_REPLY)
                {
                    if (!Visible) Visible = true;
                    if (_isClickThrough) SetClickThrough(false);
                    ActivateReplyInput();
                }
                else if (id == HOTKEY_STREAM)
                {
                    ToggleStreamVisibility();
                }
                return;
            }

            if (m.Msg == WM_NCHITTEST && !_isClickThrough && !_isChatCollapsed)
            {
                Point pt = PointToClient(new Point(m.LParam.ToInt32()));
                if (pt.X >= ClientSize.Width - 18 && pt.Y >= ClientSize.Height - 18)
                {
                    m.Result = (IntPtr)HTBOTTOMRIGHT;
                    return;
                }
            }

            base.WndProc(ref m);
        }

        private void OnHoverTick(object sender, EventArgs e)
        {
            if (!Visible || _isChatCollapsed) return;

            Point cursor = Cursor.Position;
            DateTime now = DateTime.UtcNow;

            // Zona activa superior (donde vive la barra de opciones)
            Rectangle topHotZone = new Rectangle(Bounds.Left - 4, Bounds.Top - 4, Bounds.Width + 8, 42);
            bool cursorOnTop = !_isClickThrough && topHotZone.Contains(cursor);

            // Zona activa de la esquina inferior derecha para redimensionar cómodamente
            Rectangle cornerZone = new Rectangle(Bounds.Right - 22, Bounds.Bottom - 22, 24, 24);
            bool cornerHover = !_isClickThrough && cornerZone.Contains(cursor);
            if (cornerHover != _isCornerHovered)
            {
                _isCornerHovered = cornerHover;
                Invalidate();
            }

            // Zona activa inferior (barra de escritura)
            Rectangle inputZone = new Rectangle(Bounds.Left - 4, Bounds.Bottom - 44, Bounds.Width + 8, 48);
            bool cursorOnInput = !_isClickThrough && inputZone.Contains(cursor);
            if (cursorOnInput)
            {
                _lastInputHoverUtc = now;
            }
            bool shouldInputHover = cursorOnInput || ((now - _lastInputHoverUtc).TotalMilliseconds < 450);
            if (shouldInputHover != _isInputHovered)
            {
                _isInputHovered = shouldInputHover;
                UpdateInputBarAppearance();
            }

            bool shouldShowHeader;
            if (_isChatCollapsed || !_config.AutoHideHeader)
            {
                shouldShowHeader = true;
            }
            else if (_isDialogOpen || _isMenuOpen || now < _forceHeaderUntilUtc)
            {
                shouldShowHeader = true;
            }
            else if (cursorOnTop)
            {
                _lastHeaderHoverUtc = now;
                shouldShowHeader = true;
            }
            else
            {
                // Mantener visible 450ms tras retirar el mouse para evitar parpadeos
                shouldShowHeader = _headerPanel.Visible && ((now - _lastHeaderHoverUtc).TotalMilliseconds < 450);
            }

            if (_headerPanel.Visible != shouldShowHeader)
            {
                _headerPanel.Visible = shouldShowHeader;
                _chatFeed.HeaderVisible = shouldShowHeader;
                if (shouldShowHeader) _headerPanel.BringToFront();
                Invalidate();
            }

            // En modo translúcido + auto-ocultar, la barra de estado también se esconde sola cuando no hay avisos recientes
            bool shouldShowStatus = !_isChatCollapsed && (!_config.TranslucentChat || !_config.AutoHideHeader || shouldShowHeader || (now < _statusVisibleUntilUtc));
            if (_lblStatusBar.Visible != shouldShowStatus)
            {
                _lblStatusBar.Visible = shouldShowStatus;
            }
        }

        private void OnHeaderMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !_isClickThrough)
            {
                _lastHeaderHoverUtc = DateTime.UtcNow;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, 0x2, 0);
            }
        }

        private void ApplyConfigToUi()
        {
            Opacity = Math.Max(0.4, Math.Min(1.0, _config.OverlayOpacity));
            _pollTimer.Interval = Math.Max(400, _config.PollIntervalMs);
            _chatFeed.ChatFontFamily = _config.FontFamilyName;
            _chatFeed.ChatFontSize = _config.FontSize;
            _chatFeed.ChatFontBold = _config.FontBold;
            _chatFeed.TextOutlineStyle = _config.TextOutlineStyle;
            _chatFeed.CustomMessageColor = AppConfig.TryParseHexColor(_config.CustomMessageColorHex);
            _chatFeed.TranslucentMode = _config.TranslucentChat;

            if (_config.TranslucentChat)
            {
                BackColor = TransparentChatControl.ChromaKeyColor;
                TransparencyKey = TransparentChatControl.ChromaKeyColor;
                _repliesPanel.BackColor = TransparentChatControl.ChromaKeyColor;
            }
            else
            {
                TransparencyKey = Color.Empty;
                BackColor = Color.FromArgb(16, 19, 25);
                _repliesPanel.BackColor = Color.FromArgb(19, 23, 31);
            }

            if (!_config.AutoHideHeader)
            {
                _headerPanel.Visible = true;
                _lblStatusBar.Visible = true;
            }

            if (_config.WatchClipboard) _clipboardTimer.Start();
            else _clipboardTimer.Stop();

            ApplyRaceTheme();
            ApplyStreamVisibility();
            UpdateInputBarAppearance();
            Invalidate();
        }

        private void BuildRaceContextMenu()
        {
            _raceMenu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(24, 28, 38),
                ForeColor = Color.FromArgb(235, 240, 248),
                ShowImageMargin = false
            };
            _raceMenu.Opening += (s, e) => { _isMenuOpen = true; };
            _raceMenu.Closed += (s, e) =>
            {
                _isMenuOpen = false;
                _lastHeaderHoverUtc = DateTime.UtcNow;
            };

            foreach (var rt in RaceThemeCatalog.All)
            {
                string themeId = rt.Id;
                var item = new ToolStripMenuItem(rt.DisplayName)
                {
                    Tag = themeId,
                    BackColor = Color.FromArgb(24, 28, 38),
                    ForeColor = rt.HeaderTitleColor,
                    ToolTipText = rt.Subtitle
                };
                item.Click += (s, e) => SelectRaceTheme(themeId);
                _raceMenu.Items.Add(item);
            }
        }

        private void OnRaceMaskClick(object sender, EventArgs e)
        {
            if (_raceMenu == null) return;
            foreach (ToolStripItem item in _raceMenu.Items)
            {
                var mi = item as ToolStripMenuItem;
                if (mi != null)
                {
                    mi.Checked = string.Equals(mi.Tag as string, _config.RaceTheme, StringComparison.OrdinalIgnoreCase);
                }
            }
            _raceMenu.Show(_btnRaceMask, new Point(0, _btnRaceMask.Height));
        }

        private void SelectRaceTheme(string themeId)
        {
            _config.RaceTheme = themeId;
            _config.Save();
            ApplyRaceTheme();
            SetStatus("Máscara activa: " + _activeTheme.DisplayName, _activeTheme.HeaderTitleColor);
        }

        private void ApplyRaceTheme()
        {
            _activeTheme = RaceThemeCatalog.GetById(_config.RaceTheme);
            _chatFeed.ActiveTheme = _activeTheme;
            _chatFeed.HeaderVisible = _headerPanel.Visible;

            _headerPanel.BackColor = _activeTheme.HeaderBg;
            _lblTitle.ForeColor = _activeTheme.HeaderTitleColor;
            UpdateHeaderTitle();

            Button[] themedBtns = new[] { _btnCollapseChat, _btnSelectArea, _btnToggleCapture, _btnLock, _btnStreamVis, _btnRaceMask, _btnDemo, _btnClear, _btnSettings, _btnClose };
            foreach (var b in themedBtns)
            {
                if (b == null) continue;
                b.BackColor = _activeTheme.ButtonBg;
                b.FlatAppearance.MouseOverBackColor = _activeTheme.ButtonHoverBg;
            }

            if (_btnRaceMask != null)
            {
                _btnRaceMask.ForeColor = _activeTheme.GlowAccent;
            }

            if (_btnTranslateReply != null)
            {
                _btnTranslateReply.BackColor = _activeTheme.SendButtonBg;
            }

            if (_btnStartTyping != null)
            {
                _btnStartTyping.BackColor = _activeTheme.ChipBg;
                _btnStartTyping.ForeColor = _activeTheme.ChipText;
                _btnStartTyping.FlatAppearance.BorderColor = _activeTheme.ChipBorder;
                _btnStartTyping.FlatAppearance.MouseOverBackColor = _activeTheme.ButtonHoverBg;
            }

            if (_btnRestoreChat != null)
            {
                _btnRestoreChat.BackColor = _activeTheme.HeaderBg;
                _btnRestoreChat.ForeColor = _activeTheme.GlowAccent;
                _btnRestoreChat.FlatAppearance.BorderColor = _activeTheme.PrimaryMetal;
                _btnRestoreChat.FlatAppearance.MouseOverBackColor = _activeTheme.ButtonHoverBg;
            }

            if (_lastReplies.Count > 0)
            {
                UpdateQuickReplies(_lastReplies);
            }

            UpdateInputBarAppearance();
            Invalidate();
        }

        private void ToggleStreamVisibility()
        {
            _config.HideFromStream = !_config.HideFromStream;
            _config.Save();
            ApplyStreamVisibility();

            if (_config.HideFromStream)
            {
                SetStatus("Transmisión: OCULTO en Discord / OBS (modo privado).", Color.FromArgb(245, 190, 105));
            }
            else if (Bounds.IntersectsWith(_config.GetCaptureRect()))
            {
                SetStatus("Transmisión: VISIBLE en Discord / OBS (mueve el overlay fuera del área OCR).", Color.FromArgb(120, 225, 155));
            }
            else
            {
                SetStatus("Transmisión: VISIBLE en Discord / OBS.", Color.FromArgb(120, 225, 155));
            }
        }

        private void ApplyStreamVisibility()
        {
            if (IsHandleCreated)
            {
                try
                {
                    SetWindowDisplayAffinity(Handle, _config.HideFromStream ? WDA_EXCLUDEFROMCAPTURE : WDA_NONE);
                }
                catch
                {
                }
            }

            if (_btnStreamVis != null)
            {
                if (_config.HideFromStream)
                {
                    _btnStreamVis.Text = "🚫";
                    _btnStreamVis.ForeColor = Color.FromArgb(245, 175, 100);
                    _toolTip.SetToolTip(_btnStreamVis, "OCULTO en Discord/OBS — Clic para hacerlo visible en transmisión (Ctrl+Shift+S)");
                }
                else
                {
                    _btnStreamVis.Text = "🎥";
                    _btnStreamVis.ForeColor = Color.FromArgb(115, 230, 150);
                    _toolTip.SetToolTip(_btnStreamVis, "VISIBLE en Discord/OBS — Clic para ocultarlo de la transmisión (Ctrl+Shift+S)");
                }
            }
        }

        private void ActivateReplyInput()
        {
            if (_isChatCollapsed) SetChatCollapsed(false);
            _isReplyBoxActive = true;
            UpdateInputBarAppearance();
            Activate();
            _txtReplyEs.Focus();
        }

        private void ToggleChatCollapsed()
        {
            SetChatCollapsed(!_isChatCollapsed);
        }

        private void SetChatCollapsed(bool collapsed)
        {
            if (_isChatCollapsed == collapsed) return;
            _isChatCollapsed = collapsed;

            if (collapsed)
            {
                _expandedWidth = Math.Max(460, Width);
                _expandedHeight = Math.Max(260, Height);

                // Ocultar chat, barra de respuestas, entrada, estado Y también la barra superior completa
                _chatFeed.Visible = false;
                _repliesPanel.Visible = false;
                _inputPanel.Visible = false;
                _lblStatusBar.Visible = false;
                _headerPanel.Visible = false;
                _isCornerHovered = false;
                _isInputHovered = false;

                // Dejar visible ÚNICAMENTE el botón flotante mínimo
                UpdateRestoreButtonAppearance();
                _btnRestoreChat.Visible = true;
                _btnRestoreChat.BringToFront();

                MinimumSize = new Size(52, 30);
                Size = new Size(_btnRestoreChat.Width + 4, _btnRestoreChat.Height + 4);
            }
            else
            {
                _unreadWhileCollapsed = 0;
                _btnRestoreChat.Visible = false;

                MinimumSize = new Size(460, 260);
                Size = new Size(Math.Max(460, _expandedWidth), Math.Max(260, _expandedHeight));

                _chatFeed.Visible = true;
                _repliesPanel.Visible = true;
                _inputPanel.Visible = true;
                _headerPanel.Visible = !_config.AutoHideHeader;
                _chatFeed.HeaderVisible = _headerPanel.Visible;
                _lastHeaderHoverUtc = DateTime.UtcNow;

                _btnCollapseChat.Text = "▲";
                _btnCollapseChat.ForeColor = Color.FromArgb(225, 230, 240);
                _toolTip.SetToolTip(_btnCollapseChat, "Ocultar todo y dejar solo el botón flotante");
                UpdateInputBarAppearance();
            }

            UpdateHeaderTitle();
            Invalidate();
        }

        private void UpdateRestoreButtonAppearance()
        {
            if (_btnRestoreChat == null) return;
            if (_unreadWhileCollapsed > 0)
            {
                _btnRestoreChat.Text = string.Format("💬 +{0}", _unreadWhileCollapsed);
                _btnRestoreChat.Width = 64;
            }
            else
            {
                _btnRestoreChat.Text = "💬▼";
                _btnRestoreChat.Width = 48;
            }

            if (_isChatCollapsed)
            {
                Size = new Size(_btnRestoreChat.Width + 4, _btnRestoreChat.Height + 4);
            }
        }

        private void UpdateHeaderTitle()
        {
            if (_lblTitle == null) return;
            string baseTitle = _activeTheme.HasOrnamentalMask
                ? "WoW • " + _activeTheme.DisplayName.Split('—')[0].Trim()
                : "WoW Chat";
            _lblTitle.Text = baseTitle;
            UpdateRestoreButtonAppearance();
        }

        private void UpdateInputBarAppearance()
        {
            if (_inputPanel == null || _txtReplyEs == null) return;

            bool hasText = _txtReplyEs.Text.Length > 0;

            if (!_config.TranslucentChat)
            {
                // Modo opaco clásico: barra siempre visible
                _btnStartTyping.Visible = false;
                _txtReplyEs.Visible = true;
                _txtReplyEs.BackColor = Color.FromArgb(30, 35, 46);
                _inputPanel.BackColor = Color.FromArgb(22, 26, 35);
                _btnTranslateReply.Visible = true;
                _inputPanel.Invalidate();
                return;
            }

            if (hasText)
            {
                // El usuario comenzó a escribir -> se oscurece suavemente para legibilidad total
                _btnStartTyping.Visible = false;
                _txtReplyEs.Visible = true;
                _inputPanel.BackColor = _activeTheme.InputActiveBg;
                _txtReplyEs.BackColor = _activeTheme.InputActiveBg;
                _btnTranslateReply.Visible = true;
            }
            else if (_isReplyBoxActive)
            {
                // Enfocado listo para escribir, pero aún sin texto -> sigue 100% transparente (solo marco fino + cursor)
                _btnStartTyping.Visible = false;
                _txtReplyEs.Visible = true;
                _inputPanel.BackColor = TransparentChatControl.ChromaKeyColor;
                _txtReplyEs.BackColor = TransparentChatControl.ChromaKeyColor;
                _btnTranslateReply.Visible = false;
            }
            else
            {
                // En reposo: 100% transparente. Si el mouse pasa por la zona inferior, muestra solo el acceso discreto para empezar a escribir
                _txtReplyEs.Visible = false;
                _btnTranslateReply.Visible = false;
                _inputPanel.BackColor = TransparentChatControl.ChromaKeyColor;
                _btnStartTyping.Visible = _isInputHovered && !_isClickThrough;
            }

            _inputPanel.Invalidate();
        }

        private void OnInputPanelPaint(object sender, PaintEventArgs e)
        {
            if (!_config.TranslucentChat) return;

            bool hasText = _txtReplyEs.Text.Length > 0;
            if (hasText)
            {
                using (var pen = new Pen(_activeTheme.GlowAccent, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 2, 1, _inputPanel.Width - 5, _inputPanel.Height - 3);
                }
            }
            else if (_isReplyBoxActive)
            {
                // Borde fino translúcido mientras el cursor parpadea esperando el primer carácter
                using (var pen = new Pen(_activeTheme.PrimaryMetal, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 2, 1, _inputPanel.Width - 5, _inputPanel.Height - 3);
                }
            }
        }

        private void AppendWelcomeGuide()
        {
            AppendSystemNote("Fondo 100% translúcido activo. Pasa el mouse por el borde superior para mostrar las opciones.");
            AppendSystemNote(string.Format("OCR nativo Windows [{0}] | Atajos: Ctrl+Shift+L (Click-Through), Ctrl+Shift+P (Pausa), Ctrl+Shift+H (Ocultar).", _ocr.ActiveLanguageTag));
            AppendSystemNote("Pulsa 'Área' en la barra superior para marcar tu chat de WoW, o 'Test' para ver una demostración.");
        }

        private void OnSelectAreaClick(object sender, EventArgs e)
        {
            bool wasRunning = _isCapturing;
            if (wasRunning) SetCapturing(false);

            _isDialogOpen = true;
            Hide();
            try
            {
                using (var selector = new RegionSelectorForm())
                {
                    if (selector.ShowDialog() == DialogResult.OK && !selector.SelectedRegion.IsEmpty)
                    {
                        _config.SetCaptureRect(selector.SelectedRegion);
                        _config.Save();
                        _ocr.ResetFrameCache();
                        _dedup.Clear();
                        SetStatus(string.Format("Área guardada: {0}x{1} en ({2},{3}). ¡Lectura iniciada!",
                            selector.SelectedRegion.Width, selector.SelectedRegion.Height,
                            selector.SelectedRegion.X, selector.SelectedRegion.Y), Color.FromArgb(120, 220, 150));
                        wasRunning = true;
                    }
                }
            }
            finally
            {
                _isDialogOpen = false;
                _forceHeaderUntilUtc = DateTime.UtcNow.AddSeconds(2.0);
                Show();
                if (wasRunning) SetCapturing(true);
            }
        }

        private void ToggleCapture()
        {
            SetCapturing(!_isCapturing);
        }

        private void SetCapturing(bool active)
        {
            _isCapturing = active;
            if (active)
            {
                _ocr.ResetFrameCache();
                _pollTimer.Start();
                _btnToggleCapture.Text = "⏸";
                _btnToggleCapture.ForeColor = Color.FromArgb(245, 200, 90);
                _lblStatusDot.ForeColor = Color.FromArgb(90, 230, 130);
                Rectangle r = _config.GetCaptureRect();
                SetStatus(string.Format("Leyendo chat ({0}x{1}) cada {2} ms...", r.Width, r.Height, _config.PollIntervalMs), Color.FromArgb(120, 220, 150));
            }
            else
            {
                _pollTimer.Stop();
                _btnToggleCapture.Text = "▶";
                _btnToggleCapture.ForeColor = Color.FromArgb(115, 230, 145);
                _lblStatusDot.ForeColor = Color.FromArgb(235, 185, 65);
                SetStatus("Captura pausada. Pulsa ▶ o Ctrl+Shift+P para reanudar.", Color.FromArgb(190, 195, 205));
            }
        }

        private void SetClickThrough(bool enable)
        {
            _isClickThrough = enable;
            int exStyle = GetWindowLong(Handle, GWL_EXSTYLE);
            if (enable)
            {
                SetWindowLong(Handle, GWL_EXSTYLE, exStyle | WS_EX_LAYERED | WS_EX_TRANSPARENT);
                _btnLock.Text = "🔒";
                _lblStatusDot.ForeColor = Color.FromArgb(95, 185, 255);
                _headerPanel.Visible = false;
                _isInputHovered = false;
                if (_txtReplyEs.Text.Length == 0) _isReplyBoxActive = false;
                UpdateInputBarAppearance();
                SetStatus("Modo Click-Through ACTIVO (clics pasan a WoW). Desbloquear: Ctrl+Shift+L", Color.FromArgb(110, 190, 255));
            }
            else
            {
                SetWindowLong(Handle, GWL_EXSTYLE, (exStyle | WS_EX_LAYERED) & ~WS_EX_TRANSPARENT);
                _btnLock.Text = "🔓";
                _lblStatusDot.ForeColor = _isCapturing ? Color.FromArgb(90, 230, 130) : Color.FromArgb(235, 185, 65);
                _forceHeaderUntilUtc = DateTime.UtcNow.AddSeconds(2.5);
                SetStatus("Overlay desbloqueado. Pasa el mouse arriba para ver las opciones.", Color.FromArgb(170, 185, 200));
            }
            Invalidate();
        }

        private async void OnPollTick(object sender, EventArgs e)
        {
            if (!_isCapturing || _isTickBusy) return;
            _isTickBusy = true;

            try
            {
                Rectangle rect = _config.GetCaptureRect();
                bool changed;
                using (Bitmap frame = _ocr.CaptureRegionIfChanged(rect, out changed))
                {
                    if (!changed || frame == null) return;

                    List<string> rawLines = await _ocr.RecognizeLinesAsync(frame);
                    List<ParsedChatLine> newLines = _dedup.ExtractNewMessages(rawLines);

                    foreach (var parsed in newLines)
                    {
                        await ProcessIncomingLineAsync(parsed);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error OCR: " + ex.Message, Color.FromArgb(240, 120, 120));
            }
            finally
            {
                _isTickBusy = false;
            }
        }

        private async void OnClipboardTick(object sender, EventArgs e)
        {
            if (!_config.WatchClipboard) return;
            try
            {
                if (!Clipboard.ContainsText()) return;
                string clip = Clipboard.GetText().Trim();
                if (clip.Length < 2 || clip.Length > 260) return;
                if (clip == _lastClipboardSeen || clip == _lastCopiedByApp) return;

                _lastClipboardSeen = clip;
                ParsedChatLine parsed = LineDeduplicator.ParseLine(clip);
                if (string.IsNullOrEmpty(parsed.ChannelTag)) parsed.ChannelTag = "Clip";
                await ProcessIncomingLineAsync(parsed);
            }
            catch
            {
                // Portapapeles temporalmente bloqueado
            }
        }

        private async void OnDemoClick(object sender, EventArgs e)
        {
            string sample = DemoMessages[_demoIndex % DemoMessages.Length];
            _demoIndex++;
            ParsedChatLine parsed = LineDeduplicator.ParseLine(sample);
            await ProcessIncomingLineAsync(parsed);
        }

        private async Task ProcessIncomingLineAsync(ParsedChatLine parsed)
        {
            SetStatus("Traduciendo...", Color.FromArgb(130, 190, 255));
            TranslationOutcome outcome = await _translator.TranslateIncomingAsync(parsed.Body, _config);

            var msg = new TranslatedMessage
            {
                Timestamp = DateTime.Now,
                ChannelTag = parsed.ChannelTag,
                Speaker = parsed.Speaker,
                OriginalText = parsed.Body,
                TranslatedText = outcome.TranslatedText,
                Replies = outcome.Replies
            };

            AppendTranslatedMessage(msg);
            if (_isChatCollapsed)
            {
                _unreadWhileCollapsed++;
                UpdateHeaderTitle();
            }
            if (msg.Replies != null && msg.Replies.Count > 0)
            {
                UpdateQuickReplies(msg.Replies);
            }

            if (!string.IsNullOrEmpty(outcome.ErrorMessage))
            {
                SetStatus("Aviso: " + outcome.ErrorMessage, Color.FromArgb(240, 165, 95));
            }
            else
            {
                SetStatus(string.Format("Traducido ({0}) a las {1:HH:mm:ss}", outcome.ProviderUsed, DateTime.Now), Color.FromArgb(145, 175, 160));
            }
        }

        private void AppendSystemNote(string note)
        {
            var entry = new ChatDisplayEntry { IsItalic = true };
            entry.PrimarySegments.Add(new ChatDisplaySegment("• " + note, Color.FromArgb(205, 215, 230), false));
            _chatFeed.AddEntry(entry);
        }

        private void AppendTranslatedMessage(TranslatedMessage msg)
        {
            var entry = new ChatDisplayEntry();

            entry.PrimarySegments.Add(new ChatDisplaySegment(
                string.Format("[{0:HH:mm}] ", msg.Timestamp),
                _activeTheme.TimestampColor,
                false));

            if (!string.IsNullOrEmpty(msg.ChannelTag))
            {
                entry.PrimarySegments.Add(new ChatDisplaySegment(
                    "[" + msg.ChannelTag + "] ",
                    _activeTheme.ChannelColor,
                    true));
            }

            if (!string.IsNullOrEmpty(msg.Speaker))
            {
                entry.PrimarySegments.Add(new ChatDisplaySegment(
                    msg.Speaker + ": ",
                    _activeTheme.SpeakerColor,
                    true));
            }

            entry.PrimarySegments.Add(new ChatDisplaySegment(
                msg.TranslatedText,
                _activeTheme.MessageColor,
                false));

            if (_config.ShowOriginalText && !string.Equals(msg.OriginalText, msg.TranslatedText, StringComparison.OrdinalIgnoreCase))
            {
                entry.SubLine = "EN: " + msg.OriginalText;
                entry.SubLineColor = _activeTheme.SubLineColor;
            }

            _chatFeed.AddEntry(entry);
        }

        private void UpdateQuickReplies(List<SuggestedReply> replies)
        {
            _lastReplies = new List<SuggestedReply>(replies);
            _repliesPanel.SuspendLayout();
            try
            {
                _repliesPanel.Controls.Clear();
                int shown = 0;
                foreach (var r in replies)
                {
                    if (shown >= 3) break;
                    string en = r.English;
                    string hint = r.SpanishHint;

                    var chip = new Button
                    {
                        Text = en,
                        AutoSize = true,
                        Height = 23,
                        FlatStyle = FlatStyle.Flat,
                        BackColor = _activeTheme.ChipBg,
                        ForeColor = _activeTheme.ChipText,
                        Font = new Font("Segoe UI", 8f),
                        Margin = new Padding(0, 0, 5, 0),
                        Padding = new Padding(5, 0, 5, 0),
                        Cursor = Cursors.Hand,
                        TabStop = false
                    };
                    chip.FlatAppearance.BorderColor = _activeTheme.ChipBorder;
                    chip.FlatAppearance.BorderSize = 1;
                    chip.FlatAppearance.MouseOverBackColor = _activeTheme.ButtonHoverBg;

                    string tip = string.IsNullOrEmpty(hint)
                        ? "Clic para copiar al portapapeles y pegar en WoW (Ctrl+V)"
                        : string.Format("Significa: \"{0}\" — Clic para copiar y pegar en WoW (Ctrl+V)", hint);
                    _toolTip.SetToolTip(chip, tip);

                    chip.Click += (s, e) => CopyReplyToClipboard(en);
                    _repliesPanel.Controls.Add(chip);
                    shown++;
                }
            }
            finally
            {
                _repliesPanel.ResumeLayout();
            }
        }

        private async Task TranslateUserReplyAsync()
        {
            string es = _txtReplyEs.Text.Trim();
            if (es.Length == 0) return;

            _btnTranslateReply.Enabled = false;
            SetStatus("Traduciendo tu respuesta al inglés...", Color.FromArgb(130, 190, 255));

            try
            {
                string en = await _translator.TranslateReplyToEnglishAsync(es, _config);
                if (!string.IsNullOrWhiteSpace(en))
                {
                    CopyReplyToClipboard(en);
                    _txtReplyEs.Clear();
                    _isReplyBoxActive = false;
                    ActiveControl = null;
                    UpdateInputBarAppearance();

                    var entry = new ChatDisplayEntry();
                    entry.PrimarySegments.Add(new ChatDisplaySegment("→ Tú (copiado): ", Color.FromArgb(115, 235, 155), true));
                    entry.PrimarySegments.Add(new ChatDisplaySegment(en, Color.FromArgb(230, 250, 235), false));
                    _chatFeed.AddEntry(entry);
                }
            }
            finally
            {
                _btnTranslateReply.Enabled = true;
            }
        }

        private void CopyReplyToClipboard(string englishText)
        {
            try
            {
                _lastCopiedByApp = englishText;
                Clipboard.SetText(englishText);
                SetStatus(string.Format("✓ Copiado: \"{0}\" — Pega en WoW con Ctrl+V", englishText), Color.FromArgb(115, 235, 150));
            }
            catch
            {
                SetStatus("No se pudo copiar al portapapeles.", Color.FromArgb(240, 120, 120));
            }
        }

        private void OnClearClick(object sender, EventArgs e)
        {
            _chatFeed.ClearEntries();
            _dedup.Clear();
            _ocr.ResetFrameCache();
            SetStatus("Historial limpiado.", Color.FromArgb(170, 180, 195));
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            _isDialogOpen = true;
            try
            {
                using (var dlg = new SettingsForm(_config, _ocr.ActiveLanguageTag, _ocr.IsEnglishAvailable))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        ApplyConfigToUi();
                        SetStatus("Configuración guardada.", Color.FromArgb(120, 220, 150));
                    }
                }
            }
            finally
            {
                _isDialogOpen = false;
                _lastHeaderHoverUtc = DateTime.UtcNow;
            }
        }

        private void SetStatus(string text, Color color)
        {
            _lblStatusBar.Text = text;
            _lblStatusBar.ForeColor = color;
            _statusVisibleUntilUtc = DateTime.UtcNow.AddSeconds(3.5);
            if (!_isChatCollapsed && !_lblStatusBar.Visible) _lblStatusBar.Visible = true;
        }
    }
}
