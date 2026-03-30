using NewtonCardPrinting;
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
    /// Client-facing form. Clients can:
    ///   1. Select a layout
    ///   2. Load their Excel file
    ///   3. Preview cards
    ///   4. Print
    ///
    /// Ctrl+K opens the admin unlock dialog.
    /// All UI is built in code — no .designer.cs file.
    /// </summary>
    public class MainForm : Form
    {
        // ── Controls ──────────────────────────────────────────────────────────
        private ComboBox cmbLayout = null!;
        private Button btnLoadExcel = null!;
        private Label lblExcelStatus = null!;
        private Button btnPrevCard = null!;
        private Button btnNextCard = null!;
        private Label lblCardCounter = null!;
        private PictureBox picPreviewFront = null!;
        private PictureBox picPreviewBack = null!;
        private Label lblFrontTag = null!;
        private Label lblBackTag = null!;
        private Button btnPrint = null!;
        private ProgressBar progressBar = null!;
        private Label lblStatus = null!;
        private Panel panelHeader = null!;
        private Panel panelSidebar = null!;
        private Panel panelPreview = null!;

        // ── State ─────────────────────────────────────────────────────────────
        private LayoutConfig? _activeLayout;
        private List<Dictionary<string, string>> _excelData = new();
        private int _previewIndex = 0;

        // ─────────────────────────────────────────────────────────────────────
        public MainForm()
        {
            InitializeComponent();
            RefreshLayoutList();
            RegisterAdminHotkey();
        }

        // ─────────────────────────────────────────────────────────────────────
        // UI CONSTRUCTION
        // ─────────────────────────────────────────────────────────────────────
        private void InitializeComponent()
        {
            this.Text = "Card Printer";
            this.Size = new Size(1100, 680);
            this.MinimumSize = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(245, 245, 245);
            this.Font = new Font("Segoe UI", 9.5f);

            BuildHeader();
            BuildSidebar();
            BuildPreviewPanel();
            BuildStatusBar();
        }

        private void BuildHeader()
        {
            panelHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(26, 35, 126),
                Padding = new Padding(16, 0, 16, 0)
            };

            var lblTitle = new Label
            {
                Text = "🖨  Zebra Card Printer",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                AutoSize = true,
                Top = 14,
                Left = 16
            };

            panelHeader.Controls.Add(lblTitle);
            this.Controls.Add(panelHeader);
        }

        private void BuildSidebar()
        {
            panelSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 270,
                BackColor = Color.White,
                Padding = new Padding(16)
            };
            panelSidebar.Top = panelHeader.Height;

            int y = 20;

            // ── Layout selection ──
            AddSidebarLabel(panelSidebar, "Layout", ref y);

            cmbLayout = new ComboBox
            {
                Left = 16,
                Top = y,
                Width = 230,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = this.Font
            };
            cmbLayout.SelectedIndexChanged += CmbLayout_SelectedIndexChanged;
            panelSidebar.Controls.Add(cmbLayout);
            y += 36;

            // ── Excel load ──
            AddSidebarSeparator(panelSidebar, ref y);
            AddSidebarLabel(panelSidebar, "Excel Data File", ref y);

            btnLoadExcel = MakeSidebarButton("📂  Load Excel File", y);
            btnLoadExcel.Click += BtnLoadExcel_Click;
            panelSidebar.Controls.Add(btnLoadExcel);
            y += 40;

            lblExcelStatus = new Label
            {
                Left = 16,
                Top = y,
                Width = 230,
                Text = "No file loaded",
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = false,
                Height = 36
            };
            panelSidebar.Controls.Add(lblExcelStatus);
            y += 44;

            // ── Navigation ──
            AddSidebarSeparator(panelSidebar, ref y);
            AddSidebarLabel(panelSidebar, "Preview Record", ref y);

            var navPanel = new Panel { Left = 16, Top = y, Width = 230, Height = 32 };

            btnPrevCard = new Button
            {
                Text = "◀",
                Width = 40,
                Height = 30,
                Left = 0,
                Top = 0,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 35, 126),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnPrevCard.FlatAppearance.BorderSize = 0;
            btnPrevCard.Click += (s, e) => NavigatePreview(-1);

            lblCardCounter = new Label
            {
                Text = "0 / 0",
                Left = 48,
                Top = 6,
                Width = 100,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9f)
            };

            btnNextCard = new Button
            {
                Text = "▶",
                Width = 40,
                Height = 30,
                Left = 186,
                Top = 0,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 35, 126),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnNextCard.FlatAppearance.BorderSize = 0;
            btnNextCard.Click += (s, e) => NavigatePreview(1);

            navPanel.Controls.AddRange(new Control[] { btnPrevCard, lblCardCounter, btnNextCard });
            panelSidebar.Controls.Add(navPanel);
            y += 44;

            // ── Print button ──
            AddSidebarSeparator(panelSidebar, ref y);

            btnPrint = new Button
            {
                Left = 16,
                Top = y,
                Width = 230,
                Height = 44,
                Text = "🖨  Print All Cards",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 125, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPrint.FlatAppearance.BorderSize = 0;
            btnPrint.Click += BtnPrint_Click;
            panelSidebar.Controls.Add(btnPrint);
            y += 54;

            progressBar = new ProgressBar
            {
                Left = 16,
                Top = y,
                Width = 230,
                Height = 14,
                Style = ProgressBarStyle.Continuous,
                Visible = false
            };
            panelSidebar.Controls.Add(progressBar);

            this.Controls.Add(panelSidebar);
        }

        private void BuildPreviewPanel()
        {
            panelPreview = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 245, 245),
                Padding = new Padding(20)
            };

            // Front label
            lblFrontTag = new Label
            {
                Text = "FRONT",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.Gray,
                AutoSize = true,
                Left = 30,
                Top = 20
            };

            // Front preview box  (CR80 aspect = ~1.588:1)
            picPreviewFront = new PictureBox
            {
                Left = 30,
                Top = 42,
                Width = 477,
                Height = 300,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            // Back label
            lblBackTag = new Label
            {
                Text = "BACK",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.Gray,
                AutoSize = true,
                Left = 30,
                Top = 360
            };

            // Back preview box
            picPreviewBack = new PictureBox
            {
                Left = 30,
                Top = 382,
                Width = 477,
                Height = 300,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(235, 235, 235),
                SizeMode = PictureBoxSizeMode.Zoom
            };

            panelPreview.Controls.AddRange(new Control[]
            {
                lblFrontTag, picPreviewFront,
                lblBackTag, picPreviewBack
            });

            this.Controls.Add(panelPreview);
        }

        private void BuildStatusBar()
        {
            lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                BackColor = Color.FromArgb(230, 230, 230),
                ForeColor = Color.FromArgb(80, 80, 80),
                Text = "  Ready — load a layout and Excel file to begin.",
                Font = new Font("Segoe UI", 8.5f),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            };
            this.Controls.Add(lblStatus);
        }

        // ─────────────────────────────────────────────────────────────────────
        // SIDEBAR HELPERS
        // ─────────────────────────────────────────────────────────────────────
        private void AddSidebarLabel(Panel parent, string text, ref int y)
        {
            var lbl = new Label
            {
                Left = 16,
                Top = y,
                AutoSize = true,
                Text = text.ToUpperInvariant(),
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.Gray
            };
            parent.Controls.Add(lbl);
            y += 20;
        }

        private void AddSidebarSeparator(Panel parent, ref int y)
        {
            var sep = new Panel
            {
                Left = 16,
                Top = y,
                Width = 230,
                Height = 1,
                BackColor = Color.FromArgb(220, 220, 220)
            };
            parent.Controls.Add(sep);
            y += 16;
        }

        private Button MakeSidebarButton(string text, int top)
        {
            var btn = new Button
            {
                Left = 16,
                Top = top,
                Width = 230,
                Height = 34,
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 35, 126),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        // ─────────────────────────────────────────────────────────────────────
        // ADMIN HOTKEY (Ctrl+K)
        // ─────────────────────────────────────────────────────────────────────
        private void RegisterAdminHotkey()
        {
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.K)
                {
                    e.SuppressKeyPress = true;
                    OpenAdminAuth();
                }
            };
        }

        private void OpenAdminAuth()
        {
            // First launch: no key set yet — prompt team to create one
            if (!AuthService.IsKeyConfigured())
            {
                using var setup = new SetActivationKeyDialog();
                if (setup.ShowDialog(this) == DialogResult.OK)
                    SetStatus("Activation key created. Admin mode unlocked.");
                return;
            }

            using var prompt = new ActivationKeyDialog();
            if (prompt.ShowDialog(this) == DialogResult.OK)
            {
                if (AuthService.ValidateKey(prompt.EnteredKey))
                {
                    SetStatus("Admin mode unlocked.");
                    using var admin = new AdminForm();
                    admin.ShowDialog(this);
                    // Refresh layouts after admin closes
                    RefreshLayoutList();
                }
                else
                {
                    MessageBox.Show("Incorrect activation key.", "Access Denied",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // LAYOUT LIST
        // ─────────────────────────────────────────────────────────────────────
        private void RefreshLayoutList()
        {
            cmbLayout.Items.Clear();
            var names = ConfigService.GetAllLayoutNames();
            foreach (var name in names)
                cmbLayout.Items.Add(name);

            if (cmbLayout.Items.Count > 0)
                cmbLayout.SelectedIndex = 0;
            else
                SetStatus("No layouts found. Use Ctrl+K to open admin and create one.");
        }

        private void CmbLayout_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbLayout.SelectedItem is string name)
            {
                _activeLayout = ConfigService.LoadLayout(name);
                UpdatePreview();
                SetStatus($"Layout loaded: {name}");
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // EXCEL LOAD
        // ─────────────────────────────────────────────────────────────────────
        private void BtnLoadExcel_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Select Excel File",
                Filter = "Excel Files|*.xlsx;*.xls",
                Multiselect = false
            };

            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                _excelData = ExcelService.LoadExcelData(dlg.FileName);
                _previewIndex = 0;

                lblExcelStatus.Text = $"✔  {Path.GetFileName(dlg.FileName)}\n{_excelData.Count} record(s) loaded";
                lblExcelStatus.ForeColor = Color.FromArgb(46, 125, 50);
                UpdatePreview();
                SetStatus($"Loaded {_excelData.Count} records from {Path.GetFileName(dlg.FileName)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load Excel:\n{ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // PREVIEW
        // ─────────────────────────────────────────────────────────────────────
        private void NavigatePreview(int delta)
        {
            if (_excelData.Count == 0) return;
            _previewIndex = Math.Clamp(_previewIndex + delta, 0, _excelData.Count - 1);
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (_activeLayout == null || _excelData.Count == 0)
            {
                picPreviewFront.Image = null;
                picPreviewBack.Image = null;
                lblCardCounter.Text = "0 / 0";
                return;
            }

            lblCardCounter.Text = $"{_previewIndex + 1} / {_excelData.Count}";

            var row = _excelData[_previewIndex];

            // Dispose old bitmaps
            picPreviewFront.Image?.Dispose();
            picPreviewBack.Image?.Dispose();

            picPreviewFront.Image = CardPreviewRenderer.RenderCard(
                _activeLayout, row, CardSide.Front,
                picPreviewFront.Width, picPreviewFront.Height);

            bool isDual = _activeLayout.Printer.Sides == PrintSides.DualSided;
            lblBackTag.Visible = isDual;
            picPreviewBack.Visible = isDual;

            if (isDual)
            {
                picPreviewBack.Image = CardPreviewRenderer.RenderCard(
                    _activeLayout, row, CardSide.Back,
                    picPreviewBack.Width, picPreviewBack.Height);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // PRINT
        // ─────────────────────────────────────────────────────────────────────
        private void BtnPrint_Click(object? sender, EventArgs e)
        {
            if (_activeLayout == null)
            {
                MessageBox.Show("Please select a layout first.", "No Layout",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_excelData.Count == 0)
            {
                MessageBox.Show("Please load an Excel file first.", "No Data",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Print {_excelData.Count} card(s) to:\n{_activeLayout.Printer.PrinterName}?",
                "Confirm Print", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            btnPrint.Enabled = false;
            progressBar.Visible = true;
            progressBar.Maximum = _excelData.Count;
            progressBar.Value = 0;

            PrintService.PrintCards(
                _activeLayout,
                _excelData,
                progressCallback: (current, total) =>
                {
                    this.Invoke(() =>
                    {
                        progressBar.Value = current;
                        SetStatus($"Printing {current} of {total}...");
                    });
                },
                errorCallback: (msg) =>
                {
                    this.Invoke(() =>
                    {
                        MessageBox.Show(msg, "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    });
                });

            btnPrint.Enabled = true;
            progressBar.Visible = false;
            SetStatus($"Done. {_excelData.Count} card(s) sent to printer.");
        }

        // ─────────────────────────────────────────────────────────────────────
        private void SetStatus(string message)
        {
            lblStatus.Text = "  " + message;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            picPreviewFront.Image?.Dispose();
            picPreviewBack.Image?.Dispose();
            base.OnFormClosed(e);
        }
    }
}