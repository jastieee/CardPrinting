using NewtonCardPrinting.Services;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NewtonCardPrinting
{
    // ── Theme shared by both dialogs ──────────────────────────────────────────
    internal static class DialogTheme
    {
        internal static readonly Color BG = Color.FromArgb(13, 17, 43);
        internal static readonly Color SURFACE = Color.FromArgb(26, 33, 72);
        internal static readonly Color ACCENT = Color.FromArgb(61, 82, 213);
        internal static readonly Color RED = Color.FromArgb(192, 40, 40);
        internal static readonly Color TEXT = Color.FromArgb(232, 236, 255);
        internal static readonly Color MUTED = Color.FromArgb(122, 138, 181);
        internal static readonly Color BORDER = Color.FromArgb(38, 48, 100);

        internal static Button MakeButton(string text, int left, int top, int width, Color bg)
        {
            var btn = new Button
            {
                Text = text,
                Left = left,
                Top = top,
                Width = width,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        internal static TextBox MakeInput(int left, int top, int width, bool password = false)
        {
            return new TextBox
            {
                Left = left,
                Top = top,
                Width = width,
                Height = 30,
                UseSystemPasswordChar = password,
                BackColor = SURFACE,
                ForeColor = TEXT,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f)
            };
        }

        internal static Label MakeLabel(string text, int left, int top, bool heading = false)
        {
            return new Label
            {
                Left = left,
                Top = top,
                AutoSize = true,
                Text = text,
                ForeColor = heading ? TEXT : MUTED,
                Font = heading
                    ? new Font("Segoe UI", 10f, FontStyle.Bold)
                    : new Font("Segoe UI", 8.5f),
                BackColor = Color.Transparent
            };
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    /// <summary>First-time setup: create the admin activation key.</summary>
    public class SetActivationKeyDialog : Form
    {
        private TextBox txtKey = null!;
        private TextBox txtConfirm = null!;
        private Button btnSet = null!;
        private Label lblError = null!;

        public SetActivationKeyDialog()
        {
            this.Text = "First Time Setup — Set Activation Key";
            this.Size = new Size(420, 300);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = DialogTheme.BG;
            this.ForeColor = DialogTheme.TEXT;
            this.Font = new Font("Segoe UI", 9.5f);

            // Header stripe
            var header = new Panel { Left = 0, Top = 0, Width = 420, Height = 52, BackColor = DialogTheme.ACCENT };
            var hIcon = new Label { Text = "🔑", Left = 14, Top = 12, AutoSize = true, Font = new Font("Segoe UI", 16f), BackColor = Color.Transparent };
            var hLbl = new Label
            {
                Text = "Set Admin Activation Key",
                Left = 48,
                Top = 16,
                AutoSize = true,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                BackColor = Color.Transparent
            };
            header.Controls.AddRange(new Control[] { hIcon, hLbl });
            this.Controls.Add(header);

            // Fields
            this.Controls.Add(DialogTheme.MakeLabel("New activation key (min. 6 characters):", 20, 72));
            txtKey = DialogTheme.MakeInput(20, 92, 364, password: true);

            this.Controls.Add(DialogTheme.MakeLabel("Confirm key:", 20, 134));
            txtConfirm = DialogTheme.MakeInput(20, 154, 364, password: true);

            lblError = new Label
            {
                Left = 20,
                Top = 196,
                Width = 364,
                ForeColor = Color.FromArgb(255, 100, 100),
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Text = "",
                BackColor = Color.Transparent
            };

            btnSet = DialogTheme.MakeButton("Set Key & Enter Admin", 20, 220, 220, DialogTheme.ACCENT);
            btnSet.DialogResult = DialogResult.None;
            btnSet.Click += BtnSet_Click;

            var btnCancel = DialogTheme.MakeButton("Cancel", 248, 220, 136, DialogTheme.RED);
            btnCancel.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] { txtKey, txtConfirm, lblError, btnSet, btnCancel });
            this.AcceptButton = btnSet;
            this.CancelButton = btnCancel;
        }

        private void BtnSet_Click(object? sender, EventArgs e)
        {
            if (txtKey.Text.Length < 6) { lblError.Text = "Key must be at least 6 characters."; return; }
            if (txtKey.Text != txtConfirm.Text) { lblError.Text = "Keys do not match."; return; }
            AuthService.SetActivationKey(txtKey.Text);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    /// <summary>Shown every Ctrl+K press — prompts for the activation key.</summary>
    public class ActivationKeyDialog : Form
    {
        private TextBox txtKey = null!;
        public string EnteredKey => txtKey.Text;

        public ActivationKeyDialog()
        {
            this.Text = "Admin Access";
            this.Size = new Size(380, 220);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = DialogTheme.BG;
            this.ForeColor = DialogTheme.TEXT;
            this.Font = new Font("Segoe UI", 9.5f);

            // Header stripe
            var header = new Panel { Left = 0, Top = 0, Width = 380, Height = 52, BackColor = DialogTheme.ACCENT };
            var hIcon = new Label { Text = "🔐", Left = 14, Top = 12, AutoSize = true, Font = new Font("Segoe UI", 16f), BackColor = Color.Transparent };
            var hLbl = new Label
            {
                Text = "Admin Access",
                Left = 48,
                Top = 16,
                AutoSize = true,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                BackColor = Color.Transparent
            };
            header.Controls.AddRange(new Control[] { hIcon, hLbl });
            this.Controls.Add(header);

            this.Controls.Add(DialogTheme.MakeLabel("Enter activation key:", 20, 70));
            txtKey = DialogTheme.MakeInput(20, 90, 326, password: true);
            this.Controls.Add(txtKey);

            var btnOk = DialogTheme.MakeButton("Unlock", 20, 138, 150, DialogTheme.ACCENT);
            btnOk.DialogResult = DialogResult.OK;

            var btnCancel = DialogTheme.MakeButton("Cancel", 178, 138, 150, DialogTheme.RED);
            btnCancel.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] { btnOk, btnCancel });
            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }
    }
}