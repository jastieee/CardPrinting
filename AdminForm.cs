using NewtonCardPrinting.Helpers;
using NewtonCardPrinting.Models;
using NewtonCardPrinting.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace NewtonCardPrinting
{
    /// <summary>
    /// Admin form: your team uses this to create/edit card layouts.
    /// Opened only via Ctrl+K + activation key from MainForm.
    /// 
    /// Features:
    ///   - Create / rename / delete layouts
    ///   - Upload front and back background images
    ///   - Add text fields, map to Excel columns, position them
    ///   - Set printer name and single/dual sided
    ///   - Live card preview
    /// </summary>
    public class AdminForm : Form
    {
        // ── Left panel: layout list ───────────────────────────────────────────
        private ListBox lstLayouts = null!;
        private Button btnNewLayout = null!;
        private Button btnDeleteLayout = null!;
        private Button btnRenameLayout = null!;

        // ── Center: tab pages ────────────────────────────────────────────────
        private TabControl tabMain = null!;

        // Tab 1 — Background
        private PictureBox picBgFront = null!;
        private PictureBox picBgBack = null!;
        private Button btnPickBgFront = null!;
        private Button btnPickBgBack = null!;
        private Label lblBgFrontPath = null!;
        private Label lblBgBackPath = null!;

        // Tab 2 — Text Fields
        private DataGridView gridFields = null!;
        private Button btnAddField = null!;
        private Button btnRemoveField = null!;

        // Tab 3 — Printer
        private ComboBox cmbPrinterName = null!;
        private RadioButton rdoSingle = null!;
        private RadioButton rdoDual = null!;
        private NumericUpDown numCopies = null!;

        // ── Right panel: preview ─────────────────────────────────────────────
        private PictureBox picPreviewFront = null!;
        private PictureBox picPreviewBack = null!;
        private Button btnRefreshPreview = null!;

        // ── Bottom ────────────────────────────────────────────────────────────
        private Button btnSave = null!;
        private Label lblAdminStatus = null!;

        // ── State ─────────────────────────────────────────────────────────────
        private LayoutConfig _current = new();

        // ─────────────────────────────────────────────────────────────────────
        public AdminForm()
        {
            InitializeComponent();
            LoadLayoutList();
        }

        // ─────────────────────────────────────────────────────────────────────
        // UI CONSTRUCTION
        // ─────────────────────────────────────────────────────────────────────
        private void InitializeComponent()
        {
            this.Text = "⚙  Admin — Layout Designer";
            this.Size = new Size(1200, 760);
            this.MinimumSize = new Size(1000, 680);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(245, 245, 245);
            this.Font = new Font("Segoe UI", 9.5f);

            BuildHeader();
            BuildLayoutListPanel();
            BuildPreviewPanel();
            BuildTabPanel();
            BuildBottomBar();
        }

        private void BuildHeader()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(40, 53, 147)
            };
            var lbl = new Label
            {
                Text = "⚙  Admin — Layout Designer",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Left = 16,
                Top = 12
            };
            header.Controls.Add(lbl);
            this.Controls.Add(header);
        }

        private void BuildLayoutListPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 200,
                BackColor = Color.White,
                Padding = new Padding(8)
            };

            var lbl = new Label
            {
                Text = "LAYOUTS",
                Left = 8,
                Top = 8,
                AutoSize = true,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.Gray
            };

            lstLayouts = new ListBox
            {
                Left = 8,
                Top = 28,
                Width = 180,
                Height = 500,
                BorderStyle = BorderStyle.FixedSingle,
                Font = this.Font
            };
            lstLayouts.SelectedIndexChanged += LstLayouts_SelectedIndexChanged;

            btnNewLayout = MakeSmallButton("+ New", 8, 540, Color.FromArgb(26, 35, 126));
            btnNewLayout.Click += BtnNewLayout_Click;

            btnRenameLayout = MakeSmallButton("Rename", 94, 540, Color.FromArgb(80, 80, 80));
            btnRenameLayout.Width = 50;
            btnRenameLayout.Click += BtnRenameLayout_Click;

            btnDeleteLayout = MakeSmallButton("Delete", 148, 540, Color.FromArgb(198, 40, 40));
            btnDeleteLayout.Width = 40;
            btnDeleteLayout.Click += BtnDeleteLayout_Click;

            panel.Controls.AddRange(new Control[] { lbl, lstLayouts, btnNewLayout, btnRenameLayout, btnDeleteLayout });
            this.Controls.Add(panel);
        }

        private void BuildPreviewPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 300,
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            var lbl = new Label
            {
                Text = "PREVIEW",
                Left = 12,
                Top = 12,
                AutoSize = true,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.Gray
            };

            var lblFront = new Label { Text = "Front", Left = 12, Top = 32, AutoSize = true, ForeColor = Color.DimGray };
            picPreviewFront = new PictureBox
            {
                Left = 12,
                Top = 52,
                Width = 270,
                Height = 170,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.WhiteSmoke,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            var lblBack = new Label { Text = "Back", Left = 12, Top = 234, AutoSize = true, ForeColor = Color.DimGray };
            picPreviewBack = new PictureBox
            {
                Left = 12,
                Top = 254,
                Width = 270,
                Height = 170,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(235, 235, 235),
                SizeMode = PictureBoxSizeMode.Zoom
            };

            btnRefreshPreview = new Button
            {
                Text = "↻  Refresh Preview",
                Left = 12,
                Top = 440,
                Width = 270,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 35, 126),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9f)
            };
            btnRefreshPreview.FlatAppearance.BorderSize = 0;
            btnRefreshPreview.Click += BtnRefreshPreview_Click;

            panel.Controls.AddRange(new Control[] { lbl, lblFront, picPreviewFront, lblBack, picPreviewBack, btnRefreshPreview });
            this.Controls.Add(panel);
        }

        private void BuildTabPanel()
        {
            tabMain = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f)
            };

            tabMain.TabPages.Add(BuildBackgroundTab());
            tabMain.TabPages.Add(BuildTextFieldsTab());
            tabMain.TabPages.Add(BuildPrinterTab());

            this.Controls.Add(tabMain);
        }

        // ── Tab 1: Background ─────────────────────────────────────────────────
        private TabPage BuildBackgroundTab()
        {
            var tab = new TabPage("  Background Images  ");
            tab.BackColor = Color.FromArgb(250, 250, 250);
            int y = 20;

            AddTabLabel(tab, "Front Background Image", 20, ref y);

            picBgFront = new PictureBox
            {
                Left = 20,
                Top = y,
                Width = 477,
                Height = 150,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            tab.Controls.Add(picBgFront);
            y += 158;

            btnPickBgFront = MakeTabButton("📂  Choose Front Image", 20, y);
            btnPickBgFront.Click += BtnPickBgFront_Click;
            tab.Controls.Add(btnPickBgFront);

            lblBgFrontPath = new Label
            {
                Left = 170,
                Top = y + 8,
                Width = 340,
                AutoSize = false,
                Height = 20,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8.5f),
                Text = "No image selected"
            };
            tab.Controls.Add(lblBgFrontPath);
            y += 50;

            AddTabLabel(tab, "Back Background Image (dual-sided only)", 20, ref y);

            picBgBack = new PictureBox
            {
                Left = 20,
                Top = y,
                Width = 477,
                Height = 150,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(235, 235, 235),
                SizeMode = PictureBoxSizeMode.Zoom
            };
            tab.Controls.Add(picBgBack);
            y += 158;

            btnPickBgBack = MakeTabButton("📂  Choose Back Image", 20, y);
            btnPickBgBack.Click += BtnPickBgBack_Click;
            tab.Controls.Add(btnPickBgBack);

            lblBgBackPath = new Label
            {
                Left = 170,
                Top = y + 8,
                Width = 340,
                AutoSize = false,
                Height = 20,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8.5f),
                Text = "No image selected"
            };
            tab.Controls.Add(lblBgBackPath);

            return tab;
        }

        // ── Tab 2: Text Fields ─────────────────────────────────────────────────
        private TabPage BuildTextFieldsTab()
        {
            var tab = new TabPage("  Text Fields  ");
            tab.BackColor = Color.FromArgb(250, 250, 250);

            var infoLbl = new Label
            {
                Left = 12,
                Top = 12,
                Width = 650,
                Text = "Add text fields below. Set X/Y position in pixels relative to card top-left corner (card = 1013 × 638 px at 300 DPI).",
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = false,
                Height = 32
            };
            tab.Controls.Add(infoLbl);

            gridFields = new DataGridView
            {
                Left = 12,
                Top = 52,
                Width = 660,
                Height = 460,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f)
            };

            // Columns
            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "FieldLabel", HeaderText = "Field Label", FillWeight = 15 });
            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "ExcelColumn", HeaderText = "Excel Column Header", FillWeight = 18 });
            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "X", HeaderText = "X (px)", FillWeight = 7 });
            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "Y", HeaderText = "Y (px)", FillWeight = 7 });
            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "FontName", HeaderText = "Font", FillWeight = 12 });
            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "FontSize", HeaderText = "Size", FillWeight = 6 });

            var boldCol = new DataGridViewCheckBoxColumn { Name = "Bold", HeaderText = "Bold", FillWeight = 5 };
            gridFields.Columns.Add(boldCol);

            var italicCol = new DataGridViewCheckBoxColumn { Name = "Italic", HeaderText = "Italic", FillWeight = 5 };
            gridFields.Columns.Add(italicCol);

            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "Color", HeaderText = "Color (hex)", FillWeight = 10 });
            gridFields.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaxWidth", HeaderText = "Max Width", FillWeight = 8 });

            var sideCol = new DataGridViewComboBoxColumn
            {
                Name = "Side",
                HeaderText = "Side",
                FillWeight = 7,
                DataSource = Enum.GetValues(typeof(CardSide))
            };
            gridFields.Columns.Add(sideCol);

            tab.Controls.Add(gridFields);

            btnAddField = MakeTabButton("+ Add Field", 12, 524);
            btnAddField.Click += BtnAddField_Click;
            tab.Controls.Add(btnAddField);

            btnRemoveField = MakeTabButton("− Remove Selected", 162, 524);
            btnRemoveField.BackColor = Color.FromArgb(198, 40, 40);
            btnRemoveField.Click += BtnRemoveField_Click;
            tab.Controls.Add(btnRemoveField);

            return tab;
        }

        // ── Tab 3: Printer ─────────────────────────────────────────────────────
        private TabPage BuildPrinterTab()
        {
            var tab = new TabPage("  Printer Settings  ");
            tab.BackColor = Color.FromArgb(250, 250, 250);
            int y = 20;

            AddTabLabel(tab, "Printer Name", 20, ref y);

            cmbPrinterName = new ComboBox
            {
                Left = 20,
                Top = y,
                Width = 400,
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = this.Font
            };
            // Populate with all installed printers
            foreach (var p in PrintService.GetAllInstalledPrinters())
                cmbPrinterName.Items.Add(p);
            tab.Controls.Add(cmbPrinterName);
            y += 44;

            AddTabLabel(tab, "Print Sides", 20, ref y);

            rdoSingle = new RadioButton { Text = "Single-Sided", Left = 20, Top = y, AutoSize = true, Checked = true };
            rdoDual = new RadioButton { Text = "Dual-Sided", Left = 140, Top = y, AutoSize = true };
            tab.Controls.AddRange(new Control[] { rdoSingle, rdoDual });
            y += 36;

            AddTabLabel(tab, "Copies Per Record", 20, ref y);

            numCopies = new NumericUpDown
            {
                Left = 20,
                Top = y,
                Width = 80,
                Minimum = 1,
                Maximum = 10,
                Value = 1
            };
            tab.Controls.Add(numCopies);

            var noteLabel = new Label
            {
                Left = 20,
                Top = y + 50,
                Width = 500,
                AutoSize = false,
                Height = 60,
                Text = "ℹ  The printer listed above will be locked — clients cannot change it.\n" +
                       "Make sure the Zebra printer is installed on this PC before saving.",
                ForeColor = Color.FromArgb(100, 100, 100),
                Font = new Font("Segoe UI", 8.5f)
            };
            tab.Controls.Add(noteLabel);

            return tab;
        }

        private void BuildBottomBar()
        {
            var bar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                BackColor = Color.White
            };

            btnSave = new Button
            {
                Text = "💾  Save Layout",
                Width = 160,
                Height = 36,
                Left = 12,
                Top = 7,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 125, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            lblAdminStatus = new Label
            {
                Left = 190,
                Top = 15,
                Width = 500,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Text = "Select or create a layout to begin."
            };

            bar.Controls.AddRange(new Control[] { btnSave, lblAdminStatus });
            this.Controls.Add(bar);
        }

        // ─────────────────────────────────────────────────────────────────────
        // LAYOUT LIST
        // ─────────────────────────────────────────────────────────────────────
        private void LoadLayoutList()
        {
            lstLayouts.Items.Clear();
            foreach (var name in ConfigService.GetAllLayoutNames())
                lstLayouts.Items.Add(name);
        }

        private void LstLayouts_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (lstLayouts.SelectedItem is string name)
            {
                var loaded = ConfigService.LoadLayout(name);
                if (loaded != null)
                {
                    _current = loaded;
                    PopulateUIFromConfig();
                    lblAdminStatus.Text = $"Editing: {name}";
                }
            }
        }

        private void BtnNewLayout_Click(object? sender, EventArgs e)
        {
            string? name = PromptInput("New Layout Name:", "New Layout");
            if (string.IsNullOrWhiteSpace(name)) return;

            _current = new LayoutConfig { LayoutName = name };
            ConfigService.SaveLayout(_current);
            LoadLayoutList();
            lstLayouts.SelectedItem = name;
            SetAdminStatus($"Created layout: {name}");
        }

        private void BtnRenameLayout_Click(object? sender, EventArgs e)
        {
            if (lstLayouts.SelectedItem is not string oldName) return;
            string? newName = PromptInput("New name:", oldName);
            if (string.IsNullOrWhiteSpace(newName)) return;

            ConfigService.RenameLayout(oldName, newName);
            LoadLayoutList();
            lstLayouts.SelectedItem = newName;
            SetAdminStatus($"Renamed to: {newName}");
        }

        private void BtnDeleteLayout_Click(object? sender, EventArgs e)
        {
            if (lstLayouts.SelectedItem is not string name) return;
            var confirm = MessageBox.Show($"Delete layout '{name}'?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            ConfigService.DeleteLayout(name);
            _current = new LayoutConfig();
            LoadLayoutList();
            SetAdminStatus($"Deleted: {name}");
        }

        // ─────────────────────────────────────────────────────────────────────
        // BACKGROUND IMAGES
        // ─────────────────────────────────────────────────────────────────────
        private void BtnPickBgFront_Click(object? sender, EventArgs e) => PickBackground(isFront: true);
        private void BtnPickBgBack_Click(object? sender, EventArgs e) => PickBackground(isFront: false);

        private void PickBackground(bool isFront)
        {
            using var dlg = new OpenFileDialog
            {
                Title = isFront ? "Select Front Background" : "Select Back Background",
                Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            string path = dlg.FileName;

            // Copy the image into the layouts folder so it's portable
            string destDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "layouts", "images");
            Directory.CreateDirectory(destDir);
            string dest = Path.Combine(destDir, Path.GetFileName(path));
            File.Copy(path, dest, overwrite: true);

            if (isFront)
            {
                _current.BackgroundImagePath = dest;
                picBgFront.Image?.Dispose();
                picBgFront.Image = Image.FromFile(dest);
                lblBgFrontPath.Text = Path.GetFileName(dest);
            }
            else
            {
                _current.BackgroundImagePathBack = dest;
                picBgBack.Image?.Dispose();
                picBgBack.Image = Image.FromFile(dest);
                lblBgBackPath.Text = Path.GetFileName(dest);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // TEXT FIELDS GRID
        // ─────────────────────────────────────────────────────────────────────
        private void BtnAddField_Click(object? sender, EventArgs e)
        {
            gridFields.Rows.Add("Field Label", "COLUMN_HEADER", 50, 50, "Arial", 14, false, false, "#000000", 0, CardSide.Front);
        }

        private void BtnRemoveField_Click(object? sender, EventArgs e)
        {
            if (gridFields.SelectedRows.Count == 0) return;
            foreach (DataGridViewRow row in gridFields.SelectedRows)
            {
                if (!row.IsNewRow)
                    gridFields.Rows.Remove(row);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // PREVIEW
        // ─────────────────────────────────────────────────────────────────────
        private void BtnRefreshPreview_Click(object? sender, EventArgs e)
        {
            CollectConfigFromUI();

            // Use dummy data for preview
            var dummyRow = new Dictionary<string, string>();
            foreach (var field in _current.TextFields)
                dummyRow[field.ExcelColumnHeader] = field.FieldLabel + " (sample)";

            picPreviewFront.Image?.Dispose();
            picPreviewBack.Image?.Dispose();

            picPreviewFront.Image = CardPreviewRenderer.RenderCard(_current, dummyRow, CardSide.Front, 270, 170);
            picPreviewBack.Image = CardPreviewRenderer.RenderCard(_current, dummyRow, CardSide.Back, 270, 170);
        }

        // ─────────────────────────────────────────────────────────────────────
        // SAVE
        // ─────────────────────────────────────────────────────────────────────
        private void BtnSave_Click(object? sender, EventArgs e)
        {
            CollectConfigFromUI();

            if (string.IsNullOrWhiteSpace(_current.LayoutName))
            {
                MessageBox.Show("Please create or select a layout first.", "No Layout",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ConfigService.SaveLayout(_current);
            SetAdminStatus($"✔  Layout '{_current.LayoutName}' saved successfully.");
        }

        // ─────────────────────────────────────────────────────────────────────
        // CONFIG SYNC
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Reads the current UI state into _current LayoutConfig.</summary>
        private void CollectConfigFromUI()
        {
            // Printer
            _current.Printer.PrinterName = cmbPrinterName.Text;
            _current.Printer.Sides = rdoDual.Checked ? PrintSides.DualSided : PrintSides.SingleSided;
            _current.Printer.CopiesPerRecord = (int)numCopies.Value;

            // Text fields from grid
            _current.TextFields.Clear();
            foreach (DataGridViewRow row in gridFields.Rows)
            {
                if (row.IsNewRow) continue;
                try
                {
                    var tf = new TextFieldConfig
                    {
                        FieldLabel = row.Cells["FieldLabel"].Value?.ToString() ?? "",
                        ExcelColumnHeader = row.Cells["ExcelColumn"].Value?.ToString() ?? "",
                        X = int.TryParse(row.Cells["X"].Value?.ToString(), out int x) ? x : 0,
                        Y = int.TryParse(row.Cells["Y"].Value?.ToString(), out int yv) ? yv : 0,
                        FontName = row.Cells["FontName"].Value?.ToString() ?? "Arial",
                        FontSize = float.TryParse(row.Cells["FontSize"].Value?.ToString(), out float fs) ? fs : 12f,
                        Bold = row.Cells["Bold"].Value is true,
                        Italic = row.Cells["Italic"].Value is true,
                        FontColor = row.Cells["Color"].Value?.ToString() ?? "#000000",
                        MaxWidth = int.TryParse(row.Cells["MaxWidth"].Value?.ToString(), out int mw) ? mw : 0,
                        Side = row.Cells["Side"].Value is CardSide cs ? cs : CardSide.Front
                    };
                    _current.TextFields.Add(tf);
                }
                catch { /* skip malformed rows */ }
            }
        }

        /// <summary>Populates the UI controls from a loaded LayoutConfig.</summary>
        private void PopulateUIFromConfig()
        {
            // Printer tab
            cmbPrinterName.Text = _current.Printer.PrinterName;
            rdoDual.Checked = _current.Printer.Sides == PrintSides.DualSided;
            rdoSingle.Checked = _current.Printer.Sides == PrintSides.SingleSided;
            numCopies.Value = Math.Max(1, _current.Printer.CopiesPerRecord);

            // Background images
            if (File.Exists(_current.BackgroundImagePath))
            {
                picBgFront.Image?.Dispose();
                picBgFront.Image = Image.FromFile(_current.BackgroundImagePath);
                lblBgFrontPath.Text = Path.GetFileName(_current.BackgroundImagePath);
            }
            else
            {
                picBgFront.Image = null;
                lblBgFrontPath.Text = "No image selected";
            }

            if (File.Exists(_current.BackgroundImagePathBack))
            {
                picBgBack.Image?.Dispose();
                picBgBack.Image = Image.FromFile(_current.BackgroundImagePathBack);
                lblBgBackPath.Text = Path.GetFileName(_current.BackgroundImagePathBack);
            }
            else
            {
                picBgBack.Image = null;
                lblBgBackPath.Text = "No image selected";
            }

            // Text fields grid
            gridFields.Rows.Clear();
            foreach (var tf in _current.TextFields)
            {
                gridFields.Rows.Add(
                    tf.FieldLabel, tf.ExcelColumnHeader,
                    tf.X, tf.Y,
                    tf.FontName, tf.FontSize,
                    tf.Bold, tf.Italic,
                    tf.FontColor, tf.MaxWidth,
                    tf.Side);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // HELPERS
        // ─────────────────────────────────────────────────────────────────────
        private void AddTabLabel(TabPage tab, string text, int left, ref int y)
        {
            var lbl = new Label
            {
                Left = left,
                Top = y,
                AutoSize = true,
                Text = text.ToUpperInvariant(),
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.Gray
            };
            tab.Controls.Add(lbl);
            y += 20;
        }

        private Button MakeTabButton(string text, int left, int top)
        {
            var btn = new Button
            {
                Left = left,
                Top = top,
                Width = 140,
                Height = 32,
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 35, 126),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Button MakeSmallButton(string text, int left, int top, Color color)
        {
            var btn = new Button
            {
                Left = left,
                Top = top,
                Width = 78,
                Height = 26,
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8f),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private string? PromptInput(string prompt, string defaultValue = "")
        {
            using var form = new Form
            {
                Text = prompt,
                Width = 340,
                Height = 130,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };
            var lbl = new Label { Left = 12, Top = 12, AutoSize = true, Text = prompt };
            var txt = new TextBox { Left = 12, Top = 34, Width = 296, Text = defaultValue };
            var ok = new Button { Text = "OK", Left = 140, Top = 62, Width = 80, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", Left = 228, Top = 62, Width = 80, DialogResult = DialogResult.Cancel };
            form.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            return form.ShowDialog(this) == DialogResult.OK ? txt.Text.Trim() : null;
        }

        private void SetAdminStatus(string msg) => lblAdminStatus.Text = msg;

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            picPreviewFront.Image?.Dispose();
            picPreviewBack.Image?.Dispose();
            picBgFront.Image?.Dispose();
            picBgBack.Image?.Dispose();
            base.OnFormClosed(e);
        }
    }
}