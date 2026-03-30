using NewtonCardPrinting.Services;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace NewtonCardPrinting
{
    // ─────────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Shown on first run (Ctrl+K when no key exists) so your team can set
    /// the activation key. Fully coded — no .designer.cs.
    /// </summary>
    public class SetActivationKeyDialog : Form
    {
        private TextBox txtKey = null!;
        private TextBox txtConfirm = null!;
        private Button btnSet = null!;
        private Label lblError = null!;

        public SetActivationKeyDialog()
        {
            this.Text = "Set Activation Key (First Time Setup)";
            this.Size = new Size(380, 240);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Font = new Font("Segoe UI", 9.5f);

            var lbl1 = new Label { Left = 20, Top = 20, AutoSize = true, Text = "Set your admin activation key:" };
            var lbl2 = new Label { Left = 20, Top = 66, AutoSize = true, Text = "Confirm key:" };

            txtKey = new TextBox { Left = 20, Top = 40, Width = 320, UseSystemPasswordChar = true };
            txtConfirm = new TextBox { Left = 20, Top = 86, Width = 320, UseSystemPasswordChar = true };

            lblError = new Label
            {
                Left = 20,
                Top = 116,
                Width = 320,
                ForeColor = Color.Red,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Text = ""
            };

            btnSet = new Button
            {
                Text = "Set Key & Enter Admin",
                Left = 20,
                Top = 148,
                Width = 200,
                Height = 36,
                DialogResult = DialogResult.None,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 35, 126),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnSet.FlatAppearance.BorderSize = 0;
            btnSet.Click += BtnSet_Click;

            var btnCancel = new Button
            {
                Text = "Cancel",
                Left = 228,
                Top = 148,
                Width = 112,
                Height = 36,
                DialogResult = DialogResult.Cancel
            };

            this.Controls.AddRange(new Control[] { lbl1, lbl2, txtKey, txtConfirm, lblError, btnSet, btnCancel });
            this.AcceptButton = btnSet;
            this.CancelButton = btnCancel;
        }

        private void BtnSet_Click(object? sender, EventArgs e)
        {
            if (txtKey.Text.Length < 6)
            {
                lblError.Text = "Key must be at least 6 characters.";
                return;
            }
            if (txtKey.Text != txtConfirm.Text)
            {
                lblError.Text = "Keys do not match.";
                return;
            }
            AuthService.SetActivationKey(txtKey.Text);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Shown every time Ctrl+K is pressed (after key is configured).
    /// Prompts for the activation key. Fully coded — no .designer.cs.
    /// </summary>
    public class ActivationKeyDialog : Form
    {
        private TextBox txtKey = null!;
        public string EnteredKey => txtKey.Text;

        public ActivationKeyDialog()
        {
            this.Text = "Admin Access";
            this.Size = new Size(340, 160);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Font = new Font("Segoe UI", 9.5f);

            var lbl = new Label { Left = 20, Top = 20, AutoSize = true, Text = "Enter activation key:" };

            txtKey = new TextBox
            {
                Left = 20,
                Top = 44,
                Width = 280,
                UseSystemPasswordChar = true
            };

            var btnOk = new Button
            {
                Text = "Unlock",
                Left = 20,
                Top = 80,
                Width = 120,
                Height = 34,
                DialogResult = DialogResult.OK,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 35, 126),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new Button
            {
                Text = "Cancel",
                Left = 152,
                Top = 80,
                Width = 110,
                Height = 34,
                DialogResult = DialogResult.Cancel
            };

            this.Controls.AddRange(new Control[] { lbl, txtKey, btnOk, btnCancel });
            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }
    }
}