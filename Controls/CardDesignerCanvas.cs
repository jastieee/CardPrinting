using NewtonCardPrinting.Helpers;
using NewtonCardPrinting.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace NewtonCardPrinting.Controls
{
    public class CardDesignerCanvas : Control
    {
        private const int HANDLE = 8;
        private TextFieldConfig? _dragField;
        private Point _lastMouse;
        private DragMode _mode = DragMode.None;

        public new LayoutConfig Layout { get; set; } = new();
        public CardSide Side { get; set; } = CardSide.Front;
        public TextFieldConfig? SelectedField { get; private set; }
        public float Zoom { get; set; } = 0.65f;
        public bool ShowGrid { get; set; } = true;
        public bool SnapToGrid { get; set; } = true;
        public int GridSize { get; set; } = 10;
        public Dictionary<string, string> SampleData { get; set; } = new();

        public event EventHandler? SelectionChanged;
        public event EventHandler? FieldChanged;

        public CardDesignerCanvas()
        {
            DoubleBuffered = true;
            BackColor = Color.FromArgb(226, 226, 226);
            Cursor = Cursors.Default;
            TabStop = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public Size DesignSizePx => CardPreviewRenderer.GetCanvasSize(Layout);

        public Rectangle CardRectangle
        {
            get
            {
                Size design = DesignSizePx;
                int w = Math.Max(1, (int)(design.Width * Zoom));
                int h = Math.Max(1, (int)(design.Height * Zoom));
                int x = Math.Max(40, (ClientSize.Width - w) / 2);
                int y = Math.Max(40, (ClientSize.Height - h) / 2);
                return new Rectangle(x, y, w, h);
            }
        }

        public void SelectField(TextFieldConfig? field)
        {
            SelectedField = field;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public TextFieldConfig AddField(string type)
        {
            var design = DesignSizePx;
            var f = new TextFieldConfig
            {
                FieldType = type,
                FieldLabel = type == "image" ? "Photo" : type == "box" ? "Box" : "Text",
                TemplateText = type == "image" ? "{PhotoPath}" : type == "box" ? "" : "{Name}",
                X = Math.Max(0, design.Width / 2 - 125),
                Y = Math.Max(0, design.Height / 2 - 25),
                Width = type == "image" ? 180 : 250,
                Height = type == "image" ? 180 : 50,
                FontSize = 24,
                Align = "center",
                Side = Side,
                BorderWidth = type == "box" ? 1 : 0,
                FillColor = type == "box" ? "#00FFFFFF" : "#00FFFFFF",
                StrokeColor = "#000000",
                FontColor = "#000000"
            };
            Layout.TextFields.Add(f);
            SelectField(f);
            FieldChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
            return f;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(BackColor);

            var card = CardRectangle;
            using (var shadow = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
                g.FillRectangle(shadow, card.X + 8, card.Y + 8, card.Width, card.Height);

            using (Bitmap bmp = CardPreviewRenderer.RenderCard(Layout, SampleData, Side, card.Width, card.Height))
                g.DrawImage(bmp, card);

            if (ShowGrid) DrawGrid(g, card);
            DrawFieldFrames(g, card);
            DrawRulers(g, card);
            DrawOrientationWatermark(g, card);
        }

        private void DrawGrid(Graphics g, Rectangle card)
        {
            int grid = Math.Max(2, (int)(GridSize * Zoom));
            using var pen = new Pen(Color.FromArgb(42, 59, 79, 212), 1);
            for (int x = card.Left; x <= card.Right; x += grid) g.DrawLine(pen, x, card.Top, x, card.Bottom);
            for (int y = card.Top; y <= card.Bottom; y += grid) g.DrawLine(pen, card.Left, y, card.Right, y);
        }

        private void DrawRulers(Graphics g, Rectangle card)
        {
            using var f = new Font("Consolas", 8f, FontStyle.Bold);
            using var b = new SolidBrush(Color.FromArgb(85, 85, 85));
            string text = $"{DesignSizePx.Width} × {DesignSizePx.Height}px  |  {Zoom:P0}  |  {Side}";
            g.DrawString(text, f, b, card.Left, card.Bottom + 10);
        }

        private void DrawOrientationWatermark(Graphics g, Rectangle card)
        {
            string text = Layout.Orientation == CardOrientation.Portrait ? "PORTRAIT" : "LANDSCAPE";
            using var f = new Font("Segoe UI", 11f, FontStyle.Bold);
            using var b = new SolidBrush(Color.FromArgb(120, 70, 70, 70));
            var size = g.MeasureString(text, f);
            g.DrawString(text, f, b, card.Right - size.Width - 8, card.Top - 27);
        }

        private void DrawFieldFrames(Graphics g, Rectangle card)
        {
            foreach (var f in Layout.TextFields.Where(x => x.Side == Side))
            {
                var r = ToScreen(f, card);
                bool selected = ReferenceEquals(f, SelectedField);
                using var pen = new Pen(selected ? Color.FromArgb(30, 90, 255) : Color.FromArgb(185, 200, 40, 40), selected ? 2 : 1);
                pen.DashStyle = selected ? DashStyle.Solid : DashStyle.Dash;
                g.DrawRectangle(pen, r);

                using var bg = new SolidBrush(selected ? Color.FromArgb(30, 90, 255) : Color.FromArgb(200, 40, 40));
                using var fg = new SolidBrush(Color.White);
                using var font = new Font("Segoe UI", 7f, FontStyle.Bold);
                var label = string.IsNullOrWhiteSpace(f.FieldLabel) ? f.FieldType : f.FieldLabel;
                var sz = g.MeasureString(label, font);
                var labelRect = new RectangleF(r.Left, Math.Max(0, r.Top - 17), Math.Max(48, sz.Width + 8), 16);
                g.FillRectangle(bg, labelRect);
                g.DrawString(label, font, fg, labelRect.X + 4, labelRect.Y + 1);

                if (selected && !f.Locked) DrawHandles(g, r);
                if (f.Locked)
                {
                    using var lockFont = new Font("Segoe UI", 8f);
                    g.DrawString("LOCK", lockFont, Brushes.DimGray, r.Right - 35, r.Top + 2);
                }
            }
        }

        private void DrawHandles(Graphics g, Rectangle r)
        {
            foreach (var h in HandleRects(r))
            {
                using var br = new SolidBrush(Color.White);
                using var pen = new Pen(Color.FromArgb(30, 90, 255), 1);
                g.FillRectangle(br, h);
                g.DrawRectangle(pen, h);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            var card = CardRectangle;
            _lastMouse = e.Location;
            _mode = DragMode.None;
            _dragField = null;

            if (SelectedField != null && SelectedField.Side == Side)
            {
                var sr = ToScreen(SelectedField, card);
                _mode = HitHandle(sr, e.Location);
                if (_mode != DragMode.None && !SelectedField.Locked)
                {
                    _dragField = SelectedField;
                    return;
                }
            }

            foreach (var f in Layout.TextFields.Where(x => x.Side == Side).Reverse())
            {
                if (ToScreen(f, card).Contains(e.Location))
                {
                    SelectField(f);
                    if (!f.Locked)
                    {
                        _dragField = f;
                        _mode = DragMode.Move;
                    }
                    return;
                }
            }

            SelectField(null);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragField == null || e.Button != MouseButtons.Left || _mode == DragMode.None) return;

            int dx = (int)Math.Round((e.X - _lastMouse.X) / Zoom);
            int dy = (int)Math.Round((e.Y - _lastMouse.Y) / Zoom);
            if (dx == 0 && dy == 0) return;

            if (_mode == DragMode.Move)
            {
                _dragField.X += dx;
                _dragField.Y += dy;
            }
            else
            {
                ResizeField(_dragField, _mode, dx, dy);
            }

            KeepInsideCard(_dragField);
            if (SnapToGrid) SnapField(_dragField);
            _lastMouse = e.Location;
            FieldChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragField = null;
            _mode = DragMode.None;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (SelectedField == null) return;

            int step = e.Shift ? 10 : 1;
            if (e.KeyCode == Keys.Delete)
            {
                Layout.TextFields.Remove(SelectedField);
                SelectField(null);
                FieldChanged?.Invoke(this, EventArgs.Empty);
                return;
            }
            if (SelectedField.Locked) return;

            if (e.KeyCode == Keys.Left) SelectedField.X -= step;
            else if (e.KeyCode == Keys.Right) SelectedField.X += step;
            else if (e.KeyCode == Keys.Up) SelectedField.Y -= step;
            else if (e.KeyCode == Keys.Down) SelectedField.Y += step;
            else return;

            KeepInsideCard(SelectedField);
            FieldChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        private Rectangle ToScreen(TextFieldConfig f, Rectangle card)
            => new Rectangle(card.Left + (int)(f.X * Zoom), card.Top + (int)(f.Y * Zoom), Math.Max(2, (int)(f.Width * Zoom)), Math.Max(2, (int)(f.Height * Zoom)));

        private IEnumerable<Rectangle> HandleRects(Rectangle r)
        {
            int hs = HANDLE;
            yield return new Rectangle(r.Left - hs / 2, r.Top - hs / 2, hs, hs);
            yield return new Rectangle(r.Right - hs / 2, r.Top - hs / 2, hs, hs);
            yield return new Rectangle(r.Left - hs / 2, r.Bottom - hs / 2, hs, hs);
            yield return new Rectangle(r.Right - hs / 2, r.Bottom - hs / 2, hs, hs);
        }

        private DragMode HitHandle(Rectangle r, Point p)
        {
            var hs = HandleRects(r).ToArray();
            if (hs[0].Contains(p)) return DragMode.ResizeNW;
            if (hs[1].Contains(p)) return DragMode.ResizeNE;
            if (hs[2].Contains(p)) return DragMode.ResizeSW;
            if (hs[3].Contains(p)) return DragMode.ResizeSE;
            return DragMode.None;
        }

        private void ResizeField(TextFieldConfig f, DragMode mode, int dx, int dy)
        {
            switch (mode)
            {
                case DragMode.ResizeSE: f.Width += dx; f.Height += dy; break;
                case DragMode.ResizeSW: f.X += dx; f.Width -= dx; f.Height += dy; break;
                case DragMode.ResizeNE: f.Y += dy; f.Width += dx; f.Height -= dy; break;
                case DragMode.ResizeNW: f.X += dx; f.Y += dy; f.Width -= dx; f.Height -= dy; break;
            }
            f.Width = Math.Max(10, f.Width);
            f.Height = Math.Max(10, f.Height);
        }

        private void KeepInsideCard(TextFieldConfig f)
        {
            var s = DesignSizePx;
            f.X = Math.Max(0, Math.Min(f.X, s.Width - 5));
            f.Y = Math.Max(0, Math.Min(f.Y, s.Height - 5));
            f.Width = Math.Max(5, Math.Min(f.Width, s.Width - f.X));
            f.Height = Math.Max(5, Math.Min(f.Height, s.Height - f.Y));
        }

        private void SnapField(TextFieldConfig f)
        {
            int grid = Math.Max(1, GridSize);
            f.X = (int)Math.Round(f.X / (double)grid) * grid;
            f.Y = (int)Math.Round(f.Y / (double)grid) * grid;
        }

        private enum DragMode { None, Move, ResizeNW, ResizeNE, ResizeSW, ResizeSE }
    }
}
