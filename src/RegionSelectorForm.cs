using System;
using System.Drawing;
using System.Windows.Forms;

namespace WowChatTranslator
{
    /// <summary>
    /// Overlay a pantalla completa (multimonitor) para seleccionar el área del chat de WoW arrastrando el mouse.
    /// </summary>
    public class RegionSelectorForm : Form
    {
        private bool _dragging;
        private Point _startPoint;
        private Point _currentPoint;
        private readonly Rectangle _virtualBounds;

        public Rectangle SelectedRegion { get; private set; }

        public RegionSelectorForm()
        {
            _virtualBounds = SystemInformation.VirtualScreen;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = _virtualBounds;
            TopMost = true;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            BackColor = Color.Black;
            Opacity = 0.42;
            Cursor = Cursors.Cross;
            KeyPreview = true;

            SelectedRegion = Rectangle.Empty;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _startPoint = e.Location;
                _currentPoint = e.Location;
                Invalidate();
            }
            else if (e.Button == MouseButtons.Right)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                _currentPoint = e.Location;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_dragging || e.Button != MouseButtons.Left) return;

            _dragging = false;
            Rectangle localRect = GetCurrentLocalRect();
            if (localRect.Width >= 40 && localRect.Height >= 24)
            {
                SelectedRegion = new Rectangle(
                    localRect.X + _virtualBounds.X,
                    localRect.Y + _virtualBounds.Y,
                    localRect.Width,
                    localRect.Height);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                Invalidate();
            }
        }

        private Rectangle GetCurrentLocalRect()
        {
            int x = Math.Min(_startPoint.X, _currentPoint.X);
            int y = Math.Min(_startPoint.Y, _currentPoint.Y);
            int w = Math.Abs(_currentPoint.X - _startPoint.X);
            int h = Math.Abs(_currentPoint.Y - _startPoint.Y);
            return new Rectangle(x, y, w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            // Banner de instrucciones en el monitor principal
            Rectangle primary = Screen.PrimaryScreen.Bounds;
            int bannerX = (primary.X - _virtualBounds.X) + (primary.Width - 520) / 2;
            int bannerY = (primary.Y - _virtualBounds.Y) + 32;
            Rectangle bannerRect = new Rectangle(bannerX, bannerY, 520, 44);

            using (var bg = new SolidBrush(Color.FromArgb(235, 18, 22, 30)))
            using (var border = new Pen(Color.FromArgb(245, 200, 160, 75), 1.5f))
            using (var font = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.FromArgb(245, 235, 210)))
            {
                g.FillRectangle(bg, bannerRect);
                g.DrawRectangle(border, bannerRect);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Arrastra un rectángulo sobre el chat de WoW  |  ESC para cancelar", font, brush, bannerRect, sf);
            }

            if (_dragging)
            {
                Rectangle rect = GetCurrentLocalRect();
                using (var fill = new SolidBrush(Color.FromArgb(70, 80, 180, 255)))
                using (var pen = new Pen(Color.FromArgb(255, 240, 195, 80), 2.5f))
                {
                    g.FillRectangle(fill, rect);
                    g.DrawRectangle(pen, rect);
                }

                string dimText = string.Format("{0} x {1} px", rect.Width, rect.Height);
                using (var font = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (var textBg = new SolidBrush(Color.FromArgb(220, 15, 18, 25)))
                using (var textBrush = new SolidBrush(Color.White))
                {
                    SizeF sz = g.MeasureString(dimText, font);
                    int tx = rect.X;
                    int ty = rect.Y > 28 ? rect.Y - 24 : rect.Bottom + 6;
                    g.FillRectangle(textBg, tx, ty, sz.Width + 10, sz.Height + 4);
                    g.DrawString(dimText, font, textBrush, tx + 5, ty + 2);
                }
            }
        }
    }
}
