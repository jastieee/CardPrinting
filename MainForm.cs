using NewtonCardPrinting.Helpers;
using NewtonCardPrinting.Models;
using NewtonCardPrinting.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NewtonCardPrinting
{
    public class MainForm : Form
    {
        private ComboBox cmbLayout = null!;
        private ComboBox cmbPrinter = null!;

        private Button btnLoadExcel = null!, btnPrev = null!, btnNext = null!, btnPrint = null!;
        private RadioButton rdoLandscape = null!, rdoPortrait = null!;
        private RadioButton rdoSingle = null!, rdoDual = null!;

        private PictureBox picFront = null!, picBack = null!;
        private Label lblFile = null!, lblRecord = null!, lblStatus = null!;

        private LayoutConfig? _layout;
        private List<Dictionary<string, string>> _rows = new();
        private int _index = 0;

        private Panel previewContainer = null!;
        private TableLayoutPanel previewBody = null!;

        public MainForm()
        {
            InitializeComponent();
            LoadPrinters();
            LoadLayouts();
        }

        private void InitializeComponent()
        {
            Text = "Newton Card Printer";
            WindowState = FormWindowState.Maximized;
            BackColor = Color.FromArgb(246, 245, 241);
            Font = new Font("Segoe UI", 9f);
            KeyPreview = true;

            var sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 276,
                BackColor = Color.White,
                Padding = new Padding(24, 18, 14, 14)
            };

            previewContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(246, 245, 241)
            };

            previewBody = new TableLayoutPanel
            {
                Dock = DockStyle.None,
                Anchor = AnchorStyles.None,
                ColumnCount = 2,
                RowCount = 1,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };

            previewBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            int y = 8;

            sidebar.Controls.Add(LabelSmall("LAYOUT", y)); y += 24;
            cmbLayout = new ComboBox { Left = 24, Top = y, Width = 236, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbLayout.SelectedIndexChanged += (s, e) => LoadSelectedLayout();
            sidebar.Controls.Add(cmbLayout); y += 58;

            sidebar.Controls.Add(Line(y)); y += 28;

            sidebar.Controls.Add(LabelSmall("EXCEL DATA FILE", y)); y += 26;
            btnLoadExcel = MainButton("Load Excel File", y, Color.FromArgb(59, 79, 212));
            btnLoadExcel.Click += (s, e) => LoadExcel();
            sidebar.Controls.Add(btnLoadExcel); y += 42;

            lblFile = new Label
            {
                Left = 24,
                Top = y,
                Width = 236,
                Height = 32,
                Text = "No file loaded",
                ForeColor = Color.Gray,
                BackColor = Color.FromArgb(242, 242, 239),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0)
            };
            sidebar.Controls.Add(lblFile); y += 54;

            sidebar.Controls.Add(Line(y)); y += 28;

            sidebar.Controls.Add(LabelSmall("ORIENTATION", y)); y += 26;
            var pnlOrientation = new Panel { Left = 24, Top = y, Width = 236, Height = 38 };

            rdoLandscape = new RadioButton
            {
                Left = 0,
                Top = 0,
                Width = 112,
                Height = 34,
                Text = "Landscape",
                Appearance = Appearance.Button,
                TextAlign = ContentAlignment.MiddleCenter
            };

            rdoPortrait = new RadioButton
            {
                Left = 124,
                Top = 0,
                Width = 112,
                Height = 34,
                Text = "Portrait",
                Appearance = Appearance.Button,
                TextAlign = ContentAlignment.MiddleCenter
            };

            rdoLandscape.CheckedChanged += (s, e) => { if (rdoLandscape.Checked) ChangeOrientation(); };
            rdoPortrait.CheckedChanged += (s, e) => { if (rdoPortrait.Checked) ChangeOrientation(); };

            pnlOrientation.Controls.AddRange(new Control[] { rdoLandscape, rdoPortrait });
            sidebar.Controls.Add(pnlOrientation); y += 56;

            sidebar.Controls.Add(Line(y)); y += 28;

            sidebar.Controls.Add(LabelSmall("PRINTER", y)); y += 24;
            cmbPrinter = new ComboBox
            {
                Left = 24,
                Top = y,
                Width = 236,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            sidebar.Controls.Add(cmbPrinter); y += 50;

            sidebar.Controls.Add(LabelSmall("PRINT MODE", y)); y += 24;
            var pnlPrintMode = new Panel { Left = 24, Top = y, Width = 236, Height = 34 };

            rdoSingle = new RadioButton
            {
                Text = "Single Sided",
                Left = 0,
                Top = 4,
                Width = 112
            };

            rdoDual = new RadioButton
            {
                Text = "Dual Sided",
                Left = 124,
                Top = 4,
                Width = 112
            };

            pnlPrintMode.Controls.AddRange(new Control[] { rdoSingle, rdoDual });
            sidebar.Controls.Add(pnlPrintMode); y += 50;

            sidebar.Controls.Add(Line(y)); y += 28;

            sidebar.Controls.Add(LabelSmall("PREVIEW RECORD", y)); y += 26;
            btnPrev = new Button { Text = "◀", Left = 24, Top = y, Width = 38, Height = 34 };
            lblRecord = new Label { Left = 68, Top = y, Width = 150, Height = 34, BorderStyle = BorderStyle.FixedSingle, TextAlign = ContentAlignment.MiddleCenter, Text = "0 / 0" };
            btnNext = new Button { Text = "▶", Left = 222, Top = y, Width = 38, Height = 34 };

            btnPrev.Click += (s, e) => MoveRecord(-1);
            btnNext.Click += (s, e) => MoveRecord(1);

            sidebar.Controls.AddRange(new Control[] { btnPrev, lblRecord, btnNext }); y += 56;

            sidebar.Controls.Add(Line(y)); y += 40;

            btnPrint = MainButton("Print All Cards", y, Color.FromArgb(38, 110, 68));
            btnPrint.Click += (s, e) => PrintCards();
            sidebar.Controls.Add(btnPrint);

            picFront = PreviewBox();
            picBack = PreviewBox();

            previewBody.Controls.Add(picFront, 0, 0);
            previewBody.Controls.Add(picBack, 1, 0);

            previewContainer.Controls.Add(previewBody);
            previewContainer.Resize += (s, e) => CenterPreviewBody();

            lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                BackColor = Color.White,
                ForeColor = Color.DimGray,
                Padding = new Padding(28, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };

            Controls.Add(previewContainer);
            Controls.Add(sidebar);
            Controls.Add(lblStatus);

            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.K)
                    OpenAdmin();
            };
        }

        private void LoadPrinters()
        {
            cmbPrinter.Items.Clear();

            foreach (string printer in PrintService.GetAllInstalledPrinters())
                cmbPrinter.Items.Add(printer);

            if (cmbPrinter.Items.Count > 0)
                cmbPrinter.SelectedIndex = 0;
        }

        private void LoadLayouts()
        {
            cmbLayout.Items.Clear();

            foreach (string name in ConfigService.GetAllLayoutNames())
                cmbLayout.Items.Add(name);

            if (cmbLayout.Items.Count > 0)
                cmbLayout.SelectedIndex = 0;
        }

        private void LoadSelectedLayout()
        {
            if (cmbLayout.SelectedItem == null) return;

            string name = cmbLayout.SelectedItem.ToString() ?? "";
            _layout = ConfigService.LoadLayout(name);

            if (_layout == null)
            {
                lblStatus.Text = "Layout not found.";
                return;
            }

            rdoLandscape.Checked = _layout.Orientation == CardOrientation.Landscape;
            rdoPortrait.Checked = _layout.Orientation == CardOrientation.Portrait;

            if (!string.IsNullOrWhiteSpace(_layout.Printer.PrinterName))
            {
                if (cmbPrinter.Items.Contains(_layout.Printer.PrinterName))
                    cmbPrinter.SelectedItem = _layout.Printer.PrinterName;
                else
                    cmbPrinter.Text = _layout.Printer.PrinterName;
            }

            rdoDual.Checked = _layout.Printer.Sides == PrintSides.DualSided;
            rdoSingle.Checked = !rdoDual.Checked;

            RenderPreview();
            lblStatus.Text = $"Loaded template: {_layout.LayoutName}";
        }

        private void ChangeOrientation()
        {
            if (_layout == null) return;

            _layout.Orientation = rdoPortrait.Checked
                ? CardOrientation.Portrait
                : CardOrientation.Landscape;

            RenderPreview();
        }

        private void LoadExcel()
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "Excel/CSV Files|*.xlsx;*.xls;*.csv",
                Title = "Select Excel file"
            };

            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            _rows = ExcelService.LoadExcelData(ofd.FileName);
            _index = 0;

            lblFile.Text = Path.GetFileName(ofd.FileName);
            RenderPreview();
        }

        private void MoveRecord(int step)
        {
            if (_rows.Count == 0) return;

            _index += step;

            if (_index < 0) _index = 0;
            if (_index >= _rows.Count) _index = _rows.Count - 1;

            RenderPreview();
        }

        private void RenderPreview()
        {
            if (_layout == null)
            {
                SetNoPreview(picFront);
                SetNoPreview(picBack);
                return;
            }

            if (_rows.Count > 0)
                _index = Math.Max(0, Math.Min(_index, _rows.Count - 1));

            var row = _rows.Count > 0
                ? _rows[_index]
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            Size size = CardPreviewRenderer.GetCanvasSize(_layout);

            bool hasBack = HasBackDesign(_layout);

            previewBody.ColumnStyles.Clear();

            if (hasBack)
            {
                previewBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                previewBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            }
            else
            {
                previewBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                previewBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            }

            previewBody.Size = GetCr80PreviewSize(hasBack);
            CenterPreviewBody();

            picFront.Image?.Dispose();
            picFront.Image = CardPreviewRenderer.RenderCard(
                _layout,
                row,
                CardSide.Front,
                size.Width,
                size.Height
            );

            picBack.Visible = hasBack;

            if (hasBack)
            {
                picBack.Image?.Dispose();
                picBack.Image = CardPreviewRenderer.RenderCard(
                    _layout,
                    row,
                    CardSide.Back,
                    size.Width,
                    size.Height
                );
            }
            else
            {
                picBack.Image?.Dispose();
                picBack.Image = null;
            }

            lblRecord.Text = _rows.Count == 0 ? "0 / 0" : $"{_index + 1} / {_rows.Count}";
        }

        private Size GetCr80PreviewSize(bool hasBack)
        {
            int cardW = 380;
            int cardH = 240;

            if (_layout != null && _layout.Orientation == CardOrientation.Portrait)
                (cardW, cardH) = (cardH, cardW);

            int gap = hasBack ? 40 : 0;

            return hasBack
                ? new Size((cardW * 2) + gap, cardH)
                : new Size(cardW, cardH);
        }

        private void CenterPreviewBody()
        {
            if (previewContainer == null || previewBody == null)
                return;

            previewBody.Left = Math.Max(0, (previewContainer.ClientSize.Width - previewBody.Width) / 2);
            previewBody.Top = Math.Max(0, (previewContainer.ClientSize.Height - previewBody.Height) / 2);
        }

        private void PrintCards()
        {
            if (_layout == null)
            {
                MessageBox.Show("Please select a layout first.");
                return;
            }

            if (_rows.Count == 0)
            {
                MessageBox.Show("Please load Excel data first.");
                return;
            }

            _layout.Printer.PrinterName = cmbPrinter.Text;
            _layout.Printer.Sides = rdoDual.Checked
                ? PrintSides.DualSided
                : PrintSides.SingleSided;

            PrintService.PrintCards(
                _layout,
                _rows,
                (done, total) => Invoke(() => lblStatus.Text = $"Printing {done} / {total}"),
                err => Invoke(() => MessageBox.Show(err, "Print Error"))
            );
        }

        private void OpenAdmin()
        {
            using var admin = new AdminForm();
            admin.ShowDialog(this);

            string? selected = cmbLayout.SelectedItem?.ToString();

            LoadPrinters();
            LoadLayouts();

            if (!string.IsNullOrWhiteSpace(selected) && cmbLayout.Items.Contains(selected))
                cmbLayout.SelectedItem = selected;

            LoadSelectedLayout();
        }

        private static PictureBox PreviewBox()
        {
            return new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = Padding.Empty
            };
        }

        private static void SetNoPreview(PictureBox box)
        {
            Bitmap bmp = new Bitmap(500, 320);

            using Graphics g = Graphics.FromImage(bmp);
            g.Clear(Color.White);

            using var brush = new SolidBrush(Color.Gray);
            using var font = new Font("Segoe UI", 10);

            g.DrawString(
                "No preview",
                font,
                brush,
                new RectangleF(0, 0, bmp.Width, bmp.Height),
                new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                }
            );

            box.Image?.Dispose();
            box.Image = bmp;
        }

        private static Label LabelSmall(string text, int top)
        {
            return new Label
            {
                Text = text,
                Left = 24,
                Top = top,
                Width = 236,
                Height = 16,
                ForeColor = Color.Gray,
                Font = new Font("Consolas", 7.5f, FontStyle.Bold)
            };
        }

        private static Control Line(int top)
        {
            return new Panel
            {
                Left = 24,
                Top = top,
                Width = 236,
                Height = 1,
                BackColor = Color.FromArgb(220, 220, 220)
            };
        }

        private static Button MainButton(string text, int top, Color color)
        {
            return new Button
            {
                Text = text,
                Left = 24,
                Top = top,
                Width = 236,
                Height = 36,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
        }

        private bool HasBackDesign(LayoutConfig layout)
        {
            bool hasBackImage =
                !string.IsNullOrWhiteSpace(layout.BackgroundImagePathBack) &&
                File.Exists(layout.BackgroundImagePathBack);

            bool hasBackFields =
                layout.TextFields.Any(f => f.Side == CardSide.Back);

            return hasBackImage || hasBackFields;
        }
    }
}