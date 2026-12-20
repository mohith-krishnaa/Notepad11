using System;
using System.Drawing;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Base form for themed dialogs (dark-aware title bar, themed background).</summary>
    public class ThemedDialog : Form
    {
        protected ThemePalette P;
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;

        public ThemedDialog(ThemePalette palette, string title)
        {
            P = palette;
            Text = title;
            Font = new Font(Ui.PickUiFont(), 9.5f);
            BackColor = palette.DialogBg;
            ForeColor = palette.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            Icon = AppIcon.Get();
        }

        public static void ApplyTitleBarTheme(Form f, ThemePalette p)
        {
            try
            {
                int v = p.IsDark ? 1 : 0;
                if (NativeMethods.DwmSetWindowAttribute(f.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref v, sizeof(int)) != 0)
                    NativeMethods.DwmSetWindowAttribute(f.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref v, sizeof(int));
                // caption colour on Windows 11 (DWMWA_CAPTION_COLOR = 35); harmless if unsupported
                int caption = Ui.ColorRef(p.DialogBg);
                NativeMethods.DwmSetWindowAttribute(f.Handle, 35, ref caption, sizeof(int));
                int textColor = Ui.ColorRef(p.Text);
                NativeMethods.DwmSetWindowAttribute(f.Handle, 36, ref textColor, sizeof(int));
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBarTheme(this, P);
        }
    }

    public sealed class MessageDialog : ThemedDialog
    {
        private readonly FlatButton[] buttons;
        private int chosen = 0;
        private int defaultResult = 1;

        /// <summary>kind: 0 = OK only, 1 = OK/Cancel, 2 = Save / Don't save / Cancel, 3 = Save anyway / Save as UTF-8 / Cancel</summary>
        private MessageDialog(ThemePalette p, string title, string message, int kind, string okText)
            : base(p, title)
        {
            int w = Ui.S(460);
            int pad = Ui.S(22);
            Label lbl = new Label();
            lbl.Text = message;
            lbl.AutoSize = false;
            lbl.BackColor = Color.Transparent;
            lbl.ForeColor = p.Text;
            lbl.Font = new Font(Ui.PickUiFont(), 10f);
            Size measured = TextRenderer.MeasureText(message, lbl.Font, new Size(w - pad * 2, 1000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int textH = Math.Max(Ui.S(44), measured.Height + Ui.S(6));
            lbl.SetBounds(pad, pad, w - pad * 2, textH);
            Controls.Add(lbl);

            int btnH = Ui.S(32);
            int by = pad + textH + Ui.S(18);
            int bh = by + btnH + pad;
            ClientSize = new Size(w, bh);

            if (kind == 0)
            {
                FlatButton ok = MakeButton(okText, w - pad - Ui.S(88), by, Ui.S(88), true, 1, p);
                buttons = new FlatButton[] { ok };
                AcceptButton = null;
            }
            else if (kind == 1)
            {
                FlatButton ok = MakeButton(okText, w - pad - Ui.S(88) - Ui.S(8) - Ui.S(88), by, Ui.S(88), true, 1, p);
                FlatButton cancel = MakeButton("Cancel", w - pad - Ui.S(88), by, Ui.S(88), false, 0, p);
                buttons = new FlatButton[] { ok, cancel };
            }
            else if (kind == 2)
            {
                FlatButton save = MakeButton("Save", w - pad - Ui.S(96), by, Ui.S(96), true, 1, p);
                FlatButton dont = MakeButton("Don't save", w - pad - Ui.S(96) - Ui.S(8) - Ui.S(104), by, Ui.S(104), false, 2, p);
                FlatButton cancel = MakeButton("Cancel", w - pad - Ui.S(96) - Ui.S(8) - Ui.S(104) - Ui.S(8) - Ui.S(88), by, Ui.S(88), false, 0, p);
                buttons = new FlatButton[] { save, dont, cancel };
            }
            else
            {
                FlatButton anyway = MakeButton("Save anyway", w - pad - Ui.S(104), by, Ui.S(104), true, 2, p);
                FlatButton utf8 = MakeButton("Save as UTF-8", w - pad - Ui.S(104) - Ui.S(8) - Ui.S(116), by, Ui.S(116), false, 1, p);
                FlatButton cancel = MakeButton("Cancel", w - pad - Ui.S(104) - Ui.S(8) - Ui.S(116) - Ui.S(8) - Ui.S(88), by, Ui.S(88), false, 0, p);
                buttons = new FlatButton[] { anyway, utf8, cancel };
            }
            StartPosition = FormStartPosition.CenterParent;
        }

        private FlatButton MakeButton(string text, int x, int y, int w, bool accent, int result, ThemePalette p)
        {
            FlatButton b = new FlatButton();
            b.Text = text;
            b.Subtle = !accent;
            b.Accent = accent;
            b.Palette = p;
            b.BackColor = p.DialogBg;
            b.ForeColor = p.Text;
            b.SetBounds(x, y, w, Ui.S(32));
            int r = result;
            if (accent) defaultResult = result;
            b.Click += delegate { chosen = r; Close(); };
            Controls.Add(b);
            return b;
        }

        /// <summary>Shown when saving ANSI text that contains characters outside the ANSI code page. Returns 2 = save anyway, 1 = save as UTF-8, 0 = cancel.</summary>
        public static int AskLossyEncoding(IWin32Window owner, ThemePalette p, string fileName)
        {
            string msg = "\"" + fileName + "\" contains characters that cannot be represented in ANSI/Windows-1252. Saving as ANSI would replace them with '?'.\n\nSave anyway, save as UTF-8 instead, or cancel?";
            using (MessageDialog d = new MessageDialog(p, "Notepad 11", msg, 3, "Save anyway"))
            {
                d.ShowDialog(owner);
                return d.chosen;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (buttons != null && buttons.Length > 0) buttons[0].Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { chosen = 0; Close(); return true; }
            if (keyData == Keys.Enter)
            {
                // Enter activates the default (accent) button
                chosen = defaultResult; Close(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Shows a message box. kind: 0 OK, 1 OK/Cancel. Returns true for OK.</summary>
        public static bool Info(IWin32Window owner, ThemePalette p, string title, string message, int kind, string okText)
        {
            using (MessageDialog d = new MessageDialog(p, title, message, kind, okText ?? "OK"))
            {
                d.ShowDialog(owner);
                return d.chosen == 1;
            }
        }

        /// <summary>Save / Don't save / Cancel prompt. Returns 1 = Save, 2 = Don't save, 0 = Cancel.</summary>
        public static int AskSave(IWin32Window owner, ThemePalette p, string fileName)
        {
            string msg = "Do you want to save changes to " + fileName + "?";
            using (MessageDialog d = new MessageDialog(p, "Notepad 11", msg, 2, "Save"))
            {
                d.ShowDialog(owner);
                return d.chosen;
            }
        }
    }

    public sealed class PromptDialog : ThemedDialog
    {
        private readonly PlaceholderBox box = new PlaceholderBox();
        private string result = null;

        private PromptDialog(ThemePalette p, string title, string label, string initial, string placeholder, bool selectAll, bool numericOnly)
            : base(p, title)
        {
            int w = Ui.S(400);
            int pad = Ui.S(20);
            Label lbl = new Label();
            lbl.Text = label;
            lbl.AutoSize = false;
            lbl.BackColor = Color.Transparent;
            lbl.ForeColor = p.Text;
            lbl.Font = new Font(Ui.PickUiFont(), 9.75f);
            lbl.SetBounds(pad, pad, w - pad * 2, Ui.S(22));
            Controls.Add(lbl);

            box.Placeholder = placeholder ?? "";
            box.SetPalette(p);
            box.BackColor = p.DialogBg;
            box.SetBounds(pad, pad + Ui.S(26), w - pad * 2, Ui.S(32));
            box.Value = initial ?? "";
            box.LayoutInput();
            if (numericOnly)
            {
                box.Input.KeyPress += delegate(object s, KeyPressEventArgs e)
                {
                    if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
                };
            }
            Controls.Add(box);

            int by = pad + Ui.S(26) + Ui.S(32) + Ui.S(18);
            int btnH = Ui.S(32);
            ClientSize = new Size(w, by + btnH + pad);

            FlatButton ok = new FlatButton();
            ok.Text = "OK"; ok.Accent = true; ok.Subtle = false; ok.Palette = p; ok.BackColor = p.DialogBg;
            ok.SetBounds(w - pad - Ui.S(88), by, Ui.S(88), btnH);
            ok.Click += delegate { Accept(); };
            Controls.Add(ok);

            FlatButton cancel = new FlatButton();
            cancel.Text = "Cancel"; cancel.Subtle = false; cancel.Palette = p; cancel.BackColor = p.DialogBg;
            cancel.SetBounds(w - pad - Ui.S(88) - Ui.S(8) - Ui.S(88), by, Ui.S(88), btnH);
            cancel.Click += delegate { result = null; Close(); };
            Controls.Add(cancel);

            box.KeyDownEx += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; Accept(); }
                else if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; result = null; Close(); }
            };
        }

        private void Accept()
        {
            result = box.Value;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            box.FocusInput();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { result = null; Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public static string Show(IWin32Window owner, ThemePalette p, string title, string label, string initial, string placeholder)
        {
            using (PromptDialog d = new PromptDialog(p, title, label, initial, placeholder, true, false))
            {
                d.ShowDialog(owner);
                return d.result;
            }
        }

        public static string ShowNumber(IWin32Window owner, ThemePalette p, string title, string label, string initial)
        {
            using (PromptDialog d = new PromptDialog(p, title, label, initial, "", true, true))
            {
                d.ShowDialog(owner);
                return d.result;
            }
        }
    }
}
