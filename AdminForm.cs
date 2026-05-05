using NewtonCardPrinting.Controls;
using NewtonCardPrinting.Helpers;
using NewtonCardPrinting.Models;
using NewtonCardPrinting.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NewtonCardPrinting
{
    public class AdminForm : Form
    {
        private ListBox lstLayouts = null!;
        private Button btnNew = null!, btnDuplicate = null!, btnRename = null!, btnDelete = null!, btnSave = null!;
        private Button btnBg = null!, btnAddText = null!, btnAddImage = null!, btnAddBox = null!, btnDeleteField = null!, btnColor = null!, btnBringFront = null!, btnSendBack = null!;
        private ComboBox cmbSide = null!, cmbOrientation = null!, cmbPrinter = null!, cmbType = null!, cmbAlign = null!, cmbFieldSide = null!;
        private TrackBar zoomTrack = null!;
        private Label lblZoom = null!, lblStatus = null!, lblBg = null!, lblOrientation = null!, lblFieldNotice = null!;
        private CheckBox chkGrid = null!, chkSnap = null!, chkBold = null!, chkItalic = null!, chkLocked = null!;
        private NumericUpDown numCopies = null!, numX = null!, numY = null!, numW = null!, numH = null!, numFont = null!, numBorder = null!;
        private RadioButton rdoSingle = null!, rdoDual = null!;
        private TextBox txtLabel = null!, txtTemplate = null!, txtFont = null!, txtColor = null!;
        private Panel canvasHost = null!;
        private CardDesignerCanvas canvas = null!;

        private bool _loadingProps;
        private LayoutConfig _current = new();

        private static readonly Color C_BG = Color.FromArgb(242, 242, 239);
        private static readonly Color C_SURFACE = Color.White;
        private static readonly Color C_SURFACE2 = Color.FromArgb(235, 235, 230);
        private static readonly Color C_ACCENT = Color.FromArgb(59, 79, 212);
        private static readonly Color C_GREEN = Color.FromArgb(38, 110, 68);
        private static readonly Color C_RED = Color.FromArgb(192, 40, 40);
        private static readonly Color C_TEXT = Color.FromArgb(24, 24, 24);
        private static readonly Color C_MUTED = Color.FromArgb(95, 95, 90);
        private static readonly Color C_BORDER = Color.FromArgb(215, 215, 210);

        public AdminForm()
        {
            InitializeComponent();
            LoadPrinters();
            LoadLayoutList();
            UpdateCanvasSize();
        }

        private void InitializeComponent()
        {
            Text = "Admin — CardStudio Designer";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1280, 760);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = C_BG;
            Font = new Font("Segoe UI", 9f);
            KeyPreview = true;

            //BuildHeader();
            BuildStatus();
            BuildBody();
        }

        //private void BuildHeader()
        //{
        //    var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = C_SURFACE };
        //    header.Paint += (s, e) => e.Graphics.DrawLine(new Pen(C_BORDER), 0, header.Height - 1, header.Width, header.Height - 1);

        //    var title = new Label { Text = "CardStudio Designer", AutoSize = true, Left = 18, Top = 8, Font = new Font("Segoe UI", 15f, FontStyle.Bold), ForeColor = C_TEXT };
        //    var sub = new Label { Text = "Design a real CR80 card: upload front/back layout, place placeholders like {Name}, resize, zoom, portrait/landscape.", AutoSize = true, Left = 20, Top = 38, Font = new Font("Segoe UI", 8.5f), ForeColor = C_MUTED };
        //    header.Controls.AddRange(new Control[] { title, sub });
        //    Controls.Add(header);
        //}

        private void BuildStatus()
        {
            var bar = new Panel { Dock = DockStyle.Bottom, Height = 48, BackColor = C_SURFACE };
            bar.Paint += (s, e) => e.Graphics.DrawLine(new Pen(C_BORDER), 0, 0, bar.Width, 0);

            btnSave = StudioButton("Save Template", 155, 34, C_GREEN, Color.White);
            btnSave.Left = 14;
            btnSave.Top = 7;
            btnSave.Click += (s, e) => SaveCurrentLayout();

            lblStatus = new Label { Left = 184, Top = 15, AutoSize = true, ForeColor = C_MUTED, Font = new Font("Consolas", 8.5f), Text = "Ready." };
            bar.Controls.AddRange(new Control[] { btnSave, lblStatus });
            Controls.Add(bar);
        }

        private void BuildBody()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = C_BG, Padding = Padding.Empty };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
            root.Controls.Add(BuildLeftPanel(), 0, 0);
            root.Controls.Add(BuildCenterPanel(), 1, 0);
            root.Controls.Add(BuildRightPanel(), 2, 0);
            Controls.Add(root);
        }

        private Control BuildLeftPanel()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = C_SURFACE, Padding = new Padding(12) };
            p.Paint += (s, e) => e.Graphics.DrawLine(new Pen(C_BORDER), p.Width - 1, 0, p.Width - 1, p.Height);

            var lbl = Section("TEMPLATES"); lbl.Top = 12; lbl.Left = 12;
            lstLayouts = new ListBox { Left = 12, Top = 36, Width = 220, Height = 360, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f) };
            lstLayouts.SelectedIndexChanged += (s, e) => LoadSelectedLayout();

            btnNew = StudioButton("+ New", 106, 32, C_ACCENT, Color.White); btnNew.Left = 12; btnNew.Top = 410; btnNew.Click += (s, e) => NewLayout();
            btnDuplicate = StudioButton("Duplicate", 106, 32, C_SURFACE2, C_TEXT); btnDuplicate.Left = 126; btnDuplicate.Top = 410; btnDuplicate.Click += (s, e) => DuplicateLayout();
            btnRename = StudioButton("Rename", 106, 32, C_SURFACE2, C_TEXT); btnRename.Left = 12; btnRename.Top = 450; btnRename.Click += (s, e) => RenameLayout();
            btnDelete = StudioButton("Delete", 106, 32, C_RED, Color.White); btnDelete.Left = 126; btnDelete.Top = 450; btnDelete.Click += (s, e) => DeleteLayout();

            var info = new Label
            {
                Left = 12,
                Top = 505,
                Width = 218,
                Height = 170,
                Text = "Placeholders:\r\n{Name}\r\nID No: {EmployeeNo}\r\n{Department} - {Position}\r\n\r\nExcel headers must match the text inside { }.\r\n\r\nTip: Click + Text first, then edit properties on the right.",
                ForeColor = C_MUTED,
                Font = new Font("Consolas", 8f)
            };
            p.Controls.AddRange(new Control[] { lbl, lstLayouts, btnNew, btnDuplicate, btnRename, btnDelete, info });
            return p;
        }

        private Control BuildCenterPanel()
        {
            var outer = new Panel { Dock = DockStyle.Fill, BackColor = C_BG };

            var tool = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 74,
                BackColor = C_SURFACE,
                Padding = new Padding(10, 10, 10, 8),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true
            };
            tool.Paint += (s, e) => e.Graphics.DrawLine(new Pen(C_BORDER), 0, tool.Height - 1, tool.Width, tool.Height - 1);

            cmbSide = Combo(new[] { "Front", "Back" }, 88); cmbSide.SelectedIndexChanged += (s, e) => SwitchSide();
            cmbOrientation = Combo(new[] { "Landscape", "Portrait" }, 112); cmbOrientation.SelectedIndexChanged += (s, e) => ChangeOrientation();
            lblOrientation = new Label { AutoSize = false, Width = 176, Height = 32, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(232, 238, 255), ForeColor = C_ACCENT, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Margin = new Padding(8, 0, 8, 0) };

            btnBg = StudioButton("Upload Background", 150, 32, C_SURFACE2, C_TEXT); btnBg.Click += (s, e) => UploadBackground();
            btnAddText = StudioButton("+ Text", 78, 32, C_ACCENT, Color.White); btnAddText.Click += (s, e) => AddField("text");
            btnAddImage = StudioButton("+ Image", 86, 32, C_ACCENT, Color.White); btnAddImage.Click += (s, e) => AddField("image");
            btnAddBox = StudioButton("+ Box", 72, 32, C_ACCENT, Color.White); btnAddBox.Click += (s, e) => AddField("box");

            chkGrid = new CheckBox { Text = "Grid", Width = 56, Height = 26, Checked = true, ForeColor = C_TEXT, Margin = new Padding(8, 4, 0, 0) };
            chkSnap = new CheckBox { Text = "Snap", Width = 60, Height = 26, Checked = true, ForeColor = C_TEXT, Margin = new Padding(0, 4, 8, 0) };
            chkGrid.CheckedChanged += (s, e) => { canvas.ShowGrid = chkGrid.Checked; canvas.Invalidate(); };
            chkSnap.CheckedChanged += (s, e) => { canvas.SnapToGrid = chkSnap.Checked; };

            zoomTrack = new TrackBar { Width = 150, Minimum = 25, Maximum = 200, Value = 65, TickFrequency = 25, Height = 32, Margin = new Padding(8, 0, 0, 0) };
            lblZoom = new Label { Width = 55, Height = 32, Text = "65%", TextAlign = ContentAlignment.MiddleLeft, ForeColor = C_MUTED, Font = new Font("Consolas", 8f) };
            zoomTrack.Scroll += (s, e) => ApplyZoom();

            tool.Controls.AddRange(new Control[]
            {
                SmallCaption("Side"), cmbSide,
                SmallCaption("Orientation"), cmbOrientation, lblOrientation,
                btnBg, btnAddText, btnAddImage, btnAddBox,
                chkGrid, chkSnap,
                SmallCaption("Zoom"), zoomTrack, lblZoom
            });

            canvasHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(226, 226, 226), Padding = new Padding(0) };
            canvasHost.Resize += (s, e) => UpdateCanvasSize();

            canvas = new CardDesignerCanvas { Left = 0, Top = 0, Width = 1200, Height = 900 };
            canvas.SelectionChanged += (s, e) => LoadFieldProperties();
            canvas.FieldChanged += (s, e) => { LoadFieldProperties(false); UpdateSampleData(); };
            canvasHost.Controls.Add(canvas);

            lblBg = new Label { Dock = DockStyle.Bottom, Height = 24, ForeColor = C_MUTED, Font = new Font("Consolas", 8f), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), BackColor = C_SURFACE };

            outer.Controls.Add(tool);
            outer.Controls.Add(lblBg);
            outer.Controls.Add(canvasHost);

            tool.BringToFront();
            lblBg.BringToFront();
            return outer;
        }

        private Control BuildRightPanel()
        {
            var outer = new Panel { Dock = DockStyle.Fill, BackColor = C_SURFACE };
            outer.Paint += (s, e) => e.Graphics.DrawLine(new Pen(C_BORDER), 0, 0, 0, outer.Height);

            var p = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = C_SURFACE, Padding = new Padding(14) };
            int y = 14;

            lblFieldNotice = new Label
            {
                Left = 18,
                Top = y,
                Width = 300,
                Height = 46,
                Text = "No field selected. Click + Text / + Image / + Box or click a field on the card.",
                ForeColor = C_MUTED,
                BackColor = Color.FromArgb(250, 250, 245),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(8),
                Font = new Font("Segoe UI", 8.5f)
            };
            p.Controls.Add(lblFieldNotice);
            y += 60;

            p.Controls.Add(MakeHeader("FIELD PROPERTIES", ref y));
            txtLabel = TextBoxAt(p, "Label", ref y);
            cmbType = Combo(new[] { "text", "image", "box" }, 184); AddRow(p, "Type", cmbType, ref y);
            txtTemplate = TextBoxAt(p, "Template", ref y, 86, true);
            cmbFieldSide = Combo(new[] { "Front", "Back" }, 184); AddRow(p, "Side", cmbFieldSide, ref y);

            numX = Num(0, 5000, 0); AddRow(p, "X", numX, ref y);
            numY = Num(0, 5000, 0); AddRow(p, "Y", numY, ref y);
            numW = Num(1, 5000, 250); AddRow(p, "Width", numW, ref y);
            numH = Num(1, 5000, 40); AddRow(p, "Height", numH, ref y);

            p.Controls.Add(MakeHeader("TEXT STYLE", ref y));
            txtFont = TextBoxAt(p, "Font", ref y); txtFont.Text = "Arial";
            numFont = Num(1, 200, 24); AddRow(p, "Font Size", numFont, ref y);
            chkBold = Check("Bold"); chkItalic = Check("Italic"); chkLocked = Check("Locked");
            chkBold.Left = 96; chkBold.Top = y; chkItalic.Left = 164; chkItalic.Top = y; chkLocked.Left = 235; chkLocked.Top = y; y += 34;
            p.Controls.AddRange(new Control[] { chkBold, chkItalic, chkLocked });
            cmbAlign = Combo(new[] { "left", "center", "right" }, 184); AddRow(p, "Align", cmbAlign, ref y);
            txtColor = TextBoxAt(p, "Color", ref y); txtColor.Text = "#000000";
            btnColor = StudioButton("Pick Color", 120, 28, C_SURFACE2, C_TEXT); btnColor.Left = 96; btnColor.Top = y - 2; btnColor.Click += (s, e) => PickColor(); p.Controls.Add(btnColor); y += 38;
            numBorder = Num(0, 20, 0); AddRow(p, "Border", numBorder, ref y);

            p.Controls.Add(MakeHeader("ARRANGE", ref y));
            btnBringFront = StudioButton("Bring Front", 124, 30, C_SURFACE2, C_TEXT); btnBringFront.Left = 18; btnBringFront.Top = y; btnBringFront.Click += (s, e) => BringFront();
            btnSendBack = StudioButton("Send Back", 124, 30, C_SURFACE2, C_TEXT); btnSendBack.Left = 156; btnSendBack.Top = y; btnSendBack.Click += (s, e) => SendBack(); y += 40;
            btnDeleteField = StudioButton("Delete Field", 262, 32, C_RED, Color.White); btnDeleteField.Left = 18; btnDeleteField.Top = y; btnDeleteField.Click += (s, e) => DeleteSelectedField(); y += 48;
            p.Controls.AddRange(new Control[] { btnBringFront, btnSendBack, btnDeleteField });

            p.Controls.Add(MakeHeader("PRINTER", ref y));
            cmbPrinter = Combo(Array.Empty<string>(), 262); AddRow(p, "Printer", cmbPrinter, ref y);
            rdoSingle = new RadioButton { Text = "Single Sided", Left = 96, Top = y, Width = 120, Checked = true };
            rdoDual = new RadioButton { Text = "Dual Sided", Left = 218, Top = y, Width = 105 }; y += 32;
            p.Controls.AddRange(new Control[] { rdoSingle, rdoDual });
            numCopies = Num(1, 999, 1); AddRow(p, "Copies", numCopies, ref y);

            p.AutoScrollMinSize = new Size(330, y + 30);
            WirePropertyChanges();
            outer.Controls.Add(p);
            return outer;
        }

        private void WirePropertyChanges()
        {
            foreach (Control c in new Control[] { txtLabel, txtTemplate, txtFont, txtColor })
                if (c is TextBox tb) tb.TextChanged += (s, e) => ApplyProperties();
            foreach (Control c in new Control[] { cmbType, cmbAlign, cmbFieldSide })
                if (c is ComboBox cb) cb.SelectedIndexChanged += (s, e) => ApplyProperties();
            foreach (Control c in new Control[] { numX, numY, numW, numH, numFont, numBorder })
                if (c is NumericUpDown n) n.ValueChanged += (s, e) => ApplyProperties();
            foreach (Control c in new Control[] { chkBold, chkItalic, chkLocked })
                if (c is CheckBox ck) ck.CheckedChanged += (s, e) => ApplyProperties();
            cmbPrinter.TextChanged += (s, e) => SyncPrinter();
            rdoSingle.CheckedChanged += (s, e) => SyncPrinter();
            rdoDual.CheckedChanged += (s, e) => SyncPrinter();
            numCopies.ValueChanged += (s, e) => SyncPrinter();
        }

        private void LoadPrinters()
        {
            if (cmbPrinter == null) return;
            cmbPrinter.Items.Clear();
            foreach (string p in PrinterSettings.InstalledPrinters) cmbPrinter.Items.Add(p);
        }

        private void LoadLayoutList(string? selectName = null)
        {
            lstLayouts.Items.Clear();
            foreach (var name in ConfigService.GetAllLayoutNames()) lstLayouts.Items.Add(name);
            if (lstLayouts.Items.Count == 0)
            {
                _current = new LayoutConfig { LayoutName = "Default Layout" };
                ConfigService.SaveLayout(_current);
                lstLayouts.Items.Add(_current.LayoutName);
            }
            if (!string.IsNullOrWhiteSpace(selectName) && lstLayouts.Items.Contains(selectName)) lstLayouts.SelectedItem = selectName;
            else lstLayouts.SelectedIndex = 0;
        }

        private void LoadSelectedLayout()
        {
            if (lstLayouts.SelectedItem is not string name) return;
            _current = ConfigService.LoadLayout(name) ?? new LayoutConfig { LayoutName = name };
            canvas.Layout = _current;
            cmbOrientation.SelectedItem = _current.Orientation.ToString();
            cmbPrinter.Text = _current.Printer.PrinterName;
            rdoDual.Checked = _current.Printer.Sides == PrintSides.DualSided;
            rdoSingle.Checked = !rdoDual.Checked;
            numCopies.Value = Math.Max(1, _current.Printer.CopiesPerRecord);
            SwitchSide();
            UpdateSampleData();
            canvas.SelectField(null);
            UpdateOrientationInfo();
            UpdateCanvasSize();
            SetStatus($"Loaded {_current.LayoutName}");
        }

        private void NewLayout()
        {
            string? name = Prompt.Show("New template name:", "New Card Template");
            if (string.IsNullOrWhiteSpace(name)) return;
            _current = new LayoutConfig { LayoutName = name.Trim(), Orientation = CardOrientation.Landscape };
            ConfigService.SaveLayout(_current);
            LoadLayoutList(_current.LayoutName);
        }

        private void DuplicateLayout()
        {
            if (lstLayouts.SelectedItem is not string oldName) return;
            string? name = Prompt.Show("Duplicate as:", oldName + " Copy");
            if (string.IsNullOrWhiteSpace(name)) return;
            var copy = ConfigService.LoadLayout(oldName) ?? _current;
            copy.LayoutName = name.Trim();
            ConfigService.SaveLayout(copy);
            LoadLayoutList(copy.LayoutName);
        }

        private void RenameLayout()
        {
            if (lstLayouts.SelectedItem is not string oldName) return;
            string? name = Prompt.Show("Rename template:", oldName);
            if (string.IsNullOrWhiteSpace(name) || name == oldName) return;
            ConfigService.RenameLayout(oldName, name.Trim());
            LoadLayoutList(name.Trim());
        }

        private void DeleteLayout()
        {
            if (lstLayouts.SelectedItem is not string name) return;
            if (MessageBox.Show($"Delete layout '{name}'?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            ConfigService.DeleteLayout(name);
            LoadLayoutList();
        }

        private void SaveCurrentLayout()
        {
            SyncPrinter();
            ConfigService.SaveLayout(_current);
            SetStatus($"Saved {_current.LayoutName}");
        }

        private void SwitchSide()
        {
            canvas.Side = cmbSide.SelectedIndex == 1 ? CardSide.Back : CardSide.Front;
            lblBg.Text = canvas.Side == CardSide.Front ? _current.BackgroundImagePath : _current.BackgroundImagePathBack;
            canvas.SelectField(null);
            canvas.Invalidate();
        }

        private void ChangeOrientation()
        {
            if (_current == null || cmbOrientation.SelectedItem == null) return;
            _current.Orientation = cmbOrientation.SelectedItem.ToString() == "Portrait" ? CardOrientation.Portrait : CardOrientation.Landscape;
            canvas.Layout = _current;
            UpdateOrientationInfo();
            UpdateCanvasSize();
            canvas.Invalidate();
        }

        private void UpdateOrientationInfo()
        {
            if (lblOrientation == null || canvas == null) return;
            Size s = CardPreviewRenderer.GetCanvasSize(_current);
            lblOrientation.Text = _current.Orientation == CardOrientation.Portrait
                ? $"PORTRAIT  {s.Width} × {s.Height}px"
                : $"LANDSCAPE  {s.Width} × {s.Height}px";
        }

        private void ApplyZoom()
        {
            canvas.Zoom = zoomTrack.Value / 100f;
            lblZoom.Text = zoomTrack.Value + "%";
            UpdateCanvasSize();
            canvas.Invalidate();
        }

        private void UpdateCanvasSize()
        {
            if (canvasHost == null || canvas == null) return;
            Size design = canvas.DesignSizePx;
            int neededW = (int)(design.Width * canvas.Zoom) + 120;
            int neededH = (int)(design.Height * canvas.Zoom) + 120;
            canvas.Width = Math.Max(canvasHost.ClientSize.Width - 4, neededW);
            canvas.Height = Math.Max(canvasHost.ClientSize.Height - 4, neededH);
            canvas.Invalidate();
        }

        private void UploadBackground()
        {
            using var ofd = new OpenFileDialog { Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp", Title = "Select card background" };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            string assets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "layouts", "assets");
            Directory.CreateDirectory(assets);
            string dest = Path.Combine(assets, SafeFile(_current.LayoutName) + "_" + canvas.Side + Path.GetExtension(ofd.FileName));
            File.Copy(ofd.FileName, dest, true);
            if (canvas.Side == CardSide.Front) _current.BackgroundImagePath = dest; else _current.BackgroundImagePathBack = dest;
            lblBg.Text = dest;
            canvas.Invalidate();
        }

        private void AddField(string type)
        {
            var f = canvas.AddField(type);
            if (canvas.Side == CardSide.Back && !rdoDual.Checked) rdoDual.Checked = true;
            UpdateSampleData();
            LoadFieldProperties();
            SetStatus($"Added {type} field. Edit it on the right panel.");
        }

        private void LoadFieldProperties(bool full = true)
        {
            if (canvas.SelectedField == null)
            {
                SetPropsEnabled(false);
                return;
            }
            SetPropsEnabled(true);
            var f = canvas.SelectedField;
            _loadingProps = true;
            txtLabel.Text = f.FieldLabel;
            cmbType.SelectedItem = string.IsNullOrWhiteSpace(f.FieldType) ? "text" : f.FieldType;
            txtTemplate.Text = f.TemplateText;
            cmbFieldSide.SelectedItem = f.Side.ToString();
            numX.Value = Clamp(f.X, numX); numY.Value = Clamp(f.Y, numY); numW.Value = Clamp(f.Width, numW); numH.Value = Clamp(f.Height, numH);
            txtFont.Text = f.FontName; numFont.Value = Clamp((decimal)f.FontSize, numFont);
            chkBold.Checked = f.Bold; chkItalic.Checked = f.Italic; chkLocked.Checked = f.Locked;
            cmbAlign.SelectedItem = string.IsNullOrWhiteSpace(f.Align) ? "left" : f.Align;
            txtColor.Text = f.FontColor;
            numBorder.Value = Clamp(f.BorderWidth, numBorder);
            _loadingProps = false;
        }

        private void ApplyProperties()
        {
            if (_loadingProps || canvas.SelectedField == null) return;
            var f = canvas.SelectedField;
            f.FieldLabel = txtLabel.Text;
            f.FieldType = string.IsNullOrWhiteSpace(cmbType.Text) ? "text" : cmbType.Text;
            f.TemplateText = txtTemplate.Text;
            f.ExcelColumnHeader = ExtractSinglePlaceholder(txtTemplate.Text);
            f.Side = cmbFieldSide.Text == "Back" ? CardSide.Back : CardSide.Front;
            f.X = (int)numX.Value; f.Y = (int)numY.Value; f.Width = (int)numW.Value; f.Height = (int)numH.Value;
            f.FontName = string.IsNullOrWhiteSpace(txtFont.Text) ? "Arial" : txtFont.Text.Trim();
            f.FontSize = (float)numFont.Value;
            f.Bold = chkBold.Checked; f.Italic = chkItalic.Checked; f.Locked = chkLocked.Checked;
            f.Align = string.IsNullOrWhiteSpace(cmbAlign.Text) ? "left" : cmbAlign.Text;
            f.FontColor = string.IsNullOrWhiteSpace(txtColor.Text) ? "#000000" : txtColor.Text.Trim();
            f.BorderWidth = (int)numBorder.Value;

            UpdateSampleData();
            canvas.Invalidate();
        }

        private void SetPropsEnabled(bool enabled)
        {
            if (lblFieldNotice != null) lblFieldNotice.Visible = !enabled;
            foreach (Control c in new Control[] { txtLabel, cmbType, txtTemplate, cmbFieldSide, numX, numY, numW, numH, txtFont, numFont, chkBold, chkItalic, chkLocked, cmbAlign, txtColor, btnColor, numBorder, btnBringFront, btnSendBack, btnDeleteField })
                c.Enabled = enabled;
        }

        private void DeleteSelectedField()
        {
            if (canvas.SelectedField == null) return;
            _current.TextFields.Remove(canvas.SelectedField);
            canvas.SelectField(null);
            canvas.Invalidate();
        }

        private void BringFront()
        {
            var f = canvas.SelectedField; if (f == null) return;
            _current.TextFields.Remove(f); _current.TextFields.Add(f); canvas.Invalidate();
        }

        private void SendBack()
        {
            var f = canvas.SelectedField; if (f == null) return;
            _current.TextFields.Remove(f); _current.TextFields.Insert(0, f); canvas.Invalidate();
        }

        private void PickColor()
        {
            using var cd = new ColorDialog();
            cd.Color = CardPreviewRenderer.ParseColor(txtColor.Text, Color.Black);
            if (cd.ShowDialog(this) == DialogResult.OK) txtColor.Text = ColorTranslator.ToHtml(cd.Color);
        }

        private void SyncPrinter()
        {
            if (_current == null || cmbPrinter == null) return;
            _current.Printer.PrinterName = cmbPrinter.Text;
            _current.Printer.Sides = rdoDual.Checked ? PrintSides.DualSided : PrintSides.SingleSided;
            _current.Printer.CopiesPerRecord = (int)numCopies.Value;
        }

        private void UpdateSampleData()
        {
            var sample = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in _current.TextFields)
            {
                foreach (var key in ExtractPlaceholders(f.TemplateText))
                {
                    if (!sample.ContainsKey(key))
                    {
                        sample[key] = key.ToLowerInvariant().Contains("photo") || key.ToLowerInvariant().Contains("image")
                            ? ""
                            : key + " Sample";
                    }
                }
            }
            canvas.SampleData = sample;
            canvas.Invalidate();
        }

        private static List<string> ExtractPlaceholders(string value)
        {
            var list = new List<string>();
            foreach (Match m in Regex.Matches(value ?? "", @"\{([^{}]+)\}"))
            {
                string key = m.Groups[1].Value.Trim();
                if (!string.IsNullOrWhiteSpace(key) && !list.Contains(key)) list.Add(key);
            }
            return list;
        }

        private static string ExtractSinglePlaceholder(string value)
        {
            var list = ExtractPlaceholders(value);
            return list.Count == 1 ? list[0] : "";
        }

        private static string SafeFile(string name) => string.Concat((name ?? "layout").Split(Path.GetInvalidFileNameChars())).Replace(" ", "_");
        private void SetStatus(string message) => lblStatus.Text = message;
        private static decimal Clamp(decimal value, NumericUpDown num) => Math.Max(num.Minimum, Math.Min(num.Maximum, value));

        private static Label SmallCaption(string text) => new Label { Text = text, AutoSize = false, Width = Math.Max(42, text.Length * 7), Height = 32, TextAlign = ContentAlignment.MiddleRight, ForeColor = C_MUTED, Margin = new Padding(6, 0, 2, 0) };

        private static Button StudioButton(string text, int w, int h, Color back, Color fore)
        {
            var b = new Button { Text = text, Width = w, Height = h, BackColor = back, ForeColor = fore, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(4, 0, 4, 0) };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static ComboBox Combo(string[] items, int width)
        {
            var c = new ComboBox { Width = width, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(2, 1, 4, 0) };
            c.Items.AddRange(items);
            if (items.Length > 0) c.SelectedIndex = 0;
            return c;
        }

        private static NumericUpDown Num(decimal min, decimal max, decimal value) => new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, value)), Width = 184, Height = 28 };
        private static CheckBox Check(string text) => new CheckBox { Text = text, Width = 68, Height = 25, ForeColor = C_TEXT };
        private static Label Section(string text) => new Label { Text = text, Width = 300, Height = 18, Font = new Font("Consolas", 8f, FontStyle.Bold), ForeColor = C_MUTED };
        private static Control MakeHeader(string text, ref int y) { var l = Section(text); l.Left = 18; l.Top = y; y += 26; return l; }

        private static TextBox TextBoxAt(Panel p, string label, ref int y, int height = 28, bool multiline = false)
        {
            var l = new Label { Text = label, Left = 18, Top = y + 5, Width = 76, ForeColor = C_MUTED };
            var t = new TextBox { Left = 96, Top = y, Width = 210, Height = height, Multiline = multiline, ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None };
            p.Controls.AddRange(new Control[] { l, t }); y += height + 8; return t;
        }

        private static void AddRow(Panel p, string label, Control ctrl, ref int y)
        {
            var l = new Label { Text = label, Left = 18, Top = y + 5, Width = 76, ForeColor = C_MUTED };
            ctrl.Left = 96; ctrl.Top = y; ctrl.Width = Math.Min(ctrl.Width, 210);
            p.Controls.AddRange(new Control[] { l, ctrl }); y += 36;
        }

        private class Prompt : Form
        {
            private TextBox txt = null!;
            public string Result => txt.Text;
            public static string? Show(string title, string value)
            {
                using var p = new Prompt(title, value);
                return p.ShowDialog() == DialogResult.OK ? p.Result : null;
            }
            private Prompt(string title, string value)
            {
                Text = title; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Width = 420; Height = 150;
                txt = new TextBox { Left = 14, Top = 16, Width = 374, Text = value };
                var ok = new Button { Text = "OK", Left = 232, Top = 55, Width = 75, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancel", Left = 313, Top = 55, Width = 75, DialogResult = DialogResult.Cancel };
                Controls.AddRange(new Control[] { txt, ok, cancel }); AcceptButton = ok; CancelButton = cancel;
            }
        }
    }
}
