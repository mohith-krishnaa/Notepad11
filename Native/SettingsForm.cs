using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Notepad11
{
    public static class AppIcon
    {
        private static Icon cached;
        private static bool tried;
        public static Icon Get()
        {
            if (!tried)
            {
                tried = true;
                try { cached = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { cached = null; }
            }
            return cached;
        }
    }

    /// <summary>Themed settings dialog.</summary>
    public sealed class SettingsForm : ThemedDialog
    {
        private readonly AppSettings src;
        private readonly string theme;
        private readonly ComboBox fontBox = new ComboBox();
        private readonly NumericUpDown fontNum = new NumericUpDown();
        private readonly NumericUpDown tabNum = new NumericUpDown();
        private readonly ComboBox eolBox = new ComboBox();
        private readonly FlatButton themeSystem = new FlatButton();
        private readonly FlatButton themeLight = new FlatButton();
        private readonly FlatButton themeDark = new FlatButton();
        private readonly List<CheckBox> checks = new List<CheckBox>();
        private readonly CheckBox cbLineNumbers = new CheckBox();
        private readonly CheckBox cbWordWrap = new CheckBox();
        private readonly CheckBox cbWhitespace = new CheckBox();
        private readonly CheckBox cbIndentGuides = new CheckBox();
        private readonly CheckBox cbCaretLine = new CheckBox();
        private readonly CheckBox cbAutoIndent = new CheckBox();
        private readonly CheckBox cbAutoClose = new CheckBox();
        private readonly CheckBox cbSpaces = new CheckBox();
        private readonly CheckBox cbRestore = new CheckBox();
        private readonly CheckBox cbRemember = new CheckBox();
        private readonly CheckBox cbStatusBar = new CheckBox();
        private readonly CheckBox cbAutoSave = new CheckBox();
        private readonly CheckBox cbBracket = new CheckBox();
        private readonly CheckBox cbUpdates = new CheckBox();
        private readonly NumericUpDown saveDelayNum = new NumericUpDown();

        private const string Caption = "Settings";

        public SettingsForm(ThemePalette p, AppSettings settings)
            : base(p, "Settings" + " — Notepad 11")
        {
            src = settings;
            theme = settings.Theme;
            int w = Ui.S(560);
            int pad = Ui.S(22);
            int labelW = Ui.S(130);
            int y = pad;

            Label title = new Label();
            title.Text = "Settings";
            title.Font = new Font(Ui.PickUiFont(), 15f, FontStyle.Bold);
            title.ForeColor = p.Text;
            title.BackColor = Color.Transparent;
            title.AutoSize = false;
            title.SetBounds(pad, y, w - pad * 2, Ui.S(32));
            Controls.Add(title);
            y += Ui.S(42);

            // ---------------- Appearance
            y = AddHeader("Appearance", pad, y, w);
            Label themeLbl = AddLabel("App theme", pad, y, labelW);
            themeSystem.Text = "System"; themeLight.Text = "Light"; themeDark.Text = "Dark";
            FlatButton[] tbtns = new FlatButton[] { themeSystem, themeLight, themeDark };
            string[] tvals = new string[] { "system", "light", "dark" };
            int bx = pad + labelW;
            for (int i = 0; i < tbtns.Length; i++)
            {
                FlatButton b = tbtns[i];
                b.Subtle = false; b.Palette = p; b.BackColor = p.DialogBg; b.ForeColor = p.Text;
                b.SetBounds(bx, y, Ui.S(100), Ui.S(30));
                string val = tvals[i];
                b.Click += delegate { SetThemeChoice(val); };
                Controls.Add(b);
                bx += Ui.S(106);
            }
            y += Ui.S(40);

            AddLabel("Editor font", pad, y, labelW);
            fontBox.DropDownStyle = ComboBoxStyle.DropDownList;
            fontBox.FlatStyle = FlatStyle.Flat;
            fontBox.BackColor = p.InputBg; fontBox.ForeColor = p.InputFg;
            fontBox.Font = new Font(Ui.PickUiFont(), 9.5f);
            string[] prefs = new string[] { "Cascadia Mono", "Cascadia Code", "Consolas", "Lucida Console", "Courier New", "Lucida Sans Typewriter", "DejaVu Sans Mono", "JetBrains Mono", "Fira Code", "Source Code Pro", "Hack", "Segoe UI", "Tahoma", "Verdana" };
            List<string> fonts = new List<string>();
            foreach (string f in prefs) if (Ui.HasFont(f)) fonts.Add(f);
            if (!fonts.Contains(settings.FontFamily) && Ui.HasFont(settings.FontFamily)) fonts.Insert(0, settings.FontFamily);
            if (fonts.Count == 0) fonts.Add(FontFamily.GenericMonospace.Name);
            foreach (string f in fonts) fontBox.Items.Add(f);
            fontBox.SelectedItem = fonts.Contains(settings.FontFamily) ? settings.FontFamily : fonts[0];
            fontBox.SetBounds(pad + labelW, y, Ui.S(210), Ui.S(28));
            Controls.Add(fontBox);

            AddLabel("Font size", pad + labelW + Ui.S(226), y, Ui.S(66));
            fontNum.Minimum = 7; fontNum.Maximum = 40; fontNum.Value = Math.Max(7, Math.Min(40, settings.FontSize));
            StyleNumeric(fontNum, p);
            fontNum.SetBounds(pad + labelW + Ui.S(294), y, Ui.S(62), Ui.S(28));
            Controls.Add(fontNum);
            y += Ui.S(36);

            AddLabel("Tab size", pad, y, labelW);
            tabNum.Minimum = 1; tabNum.Maximum = 16; tabNum.Value = Math.Max(1, Math.Min(16, settings.TabSize));
            StyleNumeric(tabNum, p);
            tabNum.SetBounds(pad + labelW, y, Ui.S(62), Ui.S(28));
            Controls.Add(tabNum);
            y += Ui.S(42);

            // ---------------- Editor
            y = AddHeader("Editor", pad, y, w);
            int col2 = pad + Ui.S(266);
            int colW = Ui.S(250);
            int cy = y;
            AddCheck(cbLineNumbers, "Line numbers", pad, cy, colW, p, settings.LineNumbers); cy += Ui.S(28);
            AddCheck(cbWordWrap, "Word wrap", pad, cy, colW, p, settings.WordWrap); cy += Ui.S(28);
            AddCheck(cbWhitespace, "Show whitespace", pad, cy, colW, p, settings.ShowWhitespace); cy += Ui.S(28);
            AddCheck(cbIndentGuides, "Indent guides", pad, cy, colW, p, settings.IndentGuides); cy += Ui.S(28);
            AddCheck(cbCaretLine, "Highlight current line", pad, cy, colW, p, settings.HighlightCurrentLine); cy += Ui.S(28);
            AddCheck(cbStatusBar, "Show status bar", pad, cy, colW, p, settings.ShowStatusBar); cy += Ui.S(28);

            int cy2 = y;
            AddCheck(cbSpaces, "Insert spaces instead of tabs", col2, cy2, w - col2 - pad, p, settings.UseSpaces); cy2 += Ui.S(28);
            AddCheck(cbAutoIndent, "Auto-indent", col2, cy2, w - col2 - pad, p, settings.AutoIndent); cy2 += Ui.S(28);
            AddCheck(cbAutoClose, "Auto-close brackets and quotes", col2, cy2, w - col2 - pad, p, settings.AutoCloseBrackets); cy2 += Ui.S(28);
            AddCheck(cbBracket, "Highlight matching bracket", col2, cy2, w - col2 - pad, p, settings.BracketHighlight); cy2 += Ui.S(28);
            y = Math.Max(cy, cy2); cy += Ui.S(28);

            // autosave row (full width)
            AddCheck(cbAutoSave, "Auto-save files with a name (Untitled tabs still rely on session restore)", pad, y, Ui.S(380), p, settings.AutoSave);
            AddLabel("Save after (sec)", pad + Ui.S(396), y, Ui.S(92));
            saveDelayNum.Minimum = 1; saveDelayNum.Maximum = 60;
            saveDelayNum.Value = Math.Max(1, Math.Min(60, settings.AutoSaveDelaySec));
            StyleNumeric(saveDelayNum, p);
            saveDelayNum.SetBounds(pad + Ui.S(488), y, Ui.S(52), Ui.S(28));
            Controls.Add(saveDelayNum);
            y += Ui.S(38);

            AddCheck(cbUpdates, "Check for updates on startup (once a day)", pad, y, Ui.S(380), p, settings.CheckUpdatesOnStartup);
            y += Ui.S(28);

            y += Ui.S(10);

            // ---------------- Startup
            y = AddHeader("Startup & session", pad, y, w);
            AddCheck(cbRestore, "Restore open tabs on next launch", pad, y, Ui.S(300), p, settings.RestoreTabs);
            AddCheck(cbRemember, "Remember window size and position", col2, y, w - col2 - pad, p, settings.RememberWindow);
            y += Ui.S(32);

            AddLabel("Default line ending for new files", pad, y, Ui.S(230));
            eolBox.DropDownStyle = ComboBoxStyle.DropDownList;
            eolBox.FlatStyle = FlatStyle.Flat;
            eolBox.BackColor = p.InputBg; eolBox.ForeColor = p.InputFg;
            eolBox.Items.Add("Windows (CRLF)");
            eolBox.Items.Add("Classic Mac (CR)");
            eolBox.Items.Add("Unix / Linux (LF)");
            eolBox.SelectedIndex = Math.Max(0, Math.Min(2, settings.DefaultEol));
            eolBox.SetBounds(pad + Ui.S(240), y, Ui.S(180), Ui.S(28));
            Controls.Add(eolBox);
            y += Ui.S(48);

            // ---------------- Buttons
            int btnH = Ui.S(32);
            int bottom = y + btnH + pad;
            ClientSize = new Size(w, bottom);

            FlatButton reset = new FlatButton();
            reset.Text = "Reset to defaults"; reset.Subtle = false; reset.Palette = p; reset.BackColor = p.DialogBg; reset.ForeColor = p.Text;
            reset.SetBounds(pad, y, Ui.S(150), btnH);
            reset.Click += delegate { ApplyDefaults(); };
            Controls.Add(reset);

            FlatButton save = new FlatButton();
            save.Text = "OK"; save.Accent = true; save.Subtle = false; save.Palette = p; save.BackColor = p.DialogBg;
            save.SetBounds(w - pad - Ui.S(96), y, Ui.S(96), btnH);
            save.Click += delegate { ApplyTo(src); DialogResult = DialogResult.OK; Close(); };
            Controls.Add(save);

            FlatButton cancel = new FlatButton();
            cancel.Text = "Cancel"; cancel.Subtle = false; cancel.Palette = p; cancel.BackColor = p.DialogBg; cancel.ForeColor = p.Text;
            cancel.SetBounds(w - pad - Ui.S(96) - Ui.S(8) - Ui.S(96), y, Ui.S(96), btnH);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            SetThemeChoice(settings.Theme);
        }

        private void StyleNumeric(NumericUpDown n, ThemePalette p)
        {
            n.BorderStyle = BorderStyle.FixedSingle;
            n.BackColor = p.InputBg; n.ForeColor = p.InputFg;
            n.Font = new Font(Ui.PickUiFont(), 9.5f);
        }

        private int AddHeader(string text, int x, int y, int w)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font(Ui.PickUiFont(), 10.5f, FontStyle.Bold);
            lbl.ForeColor = P.Accent;
            lbl.BackColor = Color.Transparent;
            lbl.AutoSize = false;
            lbl.SetBounds(x, y, w - x * 2, Ui.S(24));
            Controls.Add(lbl);
            return y + Ui.S(28);
        }

        private Label AddLabel(string text, int x, int y, int w)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.ForeColor = P.Text;
            lbl.BackColor = Color.Transparent;
            lbl.AutoSize = false;
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            lbl.SetBounds(x, y, w, Ui.S(28));
            Controls.Add(lbl);
            return lbl;
        }

        private void AddCheck(CheckBox cb, string text, int x, int y, int w, ThemePalette p, bool value)
        {
            cb.Text = text;
            cb.Checked = value;
            cb.ForeColor = p.Text;
            cb.BackColor = p.DialogBg;
            cb.AutoSize = false;
            cb.SetBounds(x, y, w, Ui.S(24));
            checks.Add(cb);
            Controls.Add(cb);
        }

        private void SetThemeChoice(string val)
        {
            themeSystem.Checked = val == "system";
            themeLight.Checked = val == "light";
            themeDark.Checked = val == "dark";
        }

        private string GetThemeChoice()
        {
            if (themeLight.Checked) return "light";
            if (themeDark.Checked) return "dark";
            return "system";
        }

        private void ApplyDefaults()
        {
            SetThemeChoice("system");
            AppSettings d = new AppSettings();
            d.Normalize();
            int idx = fontBox.Items.IndexOf(d.FontFamily);
            if (idx >= 0) fontBox.SelectedIndex = idx;
            fontNum.Value = d.FontSize;
            tabNum.Value = d.TabSize;
            cbLineNumbers.Checked = d.LineNumbers;
            cbWordWrap.Checked = d.WordWrap;
            cbWhitespace.Checked = d.ShowWhitespace;
            cbIndentGuides.Checked = d.IndentGuides;
            cbCaretLine.Checked = d.HighlightCurrentLine;
            cbAutoIndent.Checked = d.AutoIndent;
            cbAutoClose.Checked = d.AutoCloseBrackets;
            cbSpaces.Checked = d.UseSpaces;
            cbRestore.Checked = d.RestoreTabs;
            cbRemember.Checked = d.RememberWindow;
            cbStatusBar.Checked = d.ShowStatusBar;
            cbAutoSave.Checked = d.AutoSave;
            saveDelayNum.Value = d.AutoSaveDelaySec;
            cbBracket.Checked = d.BracketHighlight;
            cbUpdates.Checked = d.CheckUpdatesOnStartup;
            eolBox.SelectedIndex = d.DefaultEol;
        }

        private void ApplyTo(AppSettings s)
        {
            s.Theme = GetThemeChoice();
            if (fontBox.SelectedItem != null) s.FontFamily = fontBox.SelectedItem.ToString();
            s.FontSize = (int)fontNum.Value;
            s.TabSize = (int)tabNum.Value;
            s.LineNumbers = cbLineNumbers.Checked;
            s.WordWrap = cbWordWrap.Checked;
            s.ShowWhitespace = cbWhitespace.Checked;
            s.IndentGuides = cbIndentGuides.Checked;
            s.HighlightCurrentLine = cbCaretLine.Checked;
            s.ShowStatusBar = cbStatusBar.Checked;
            s.UseSpaces = cbSpaces.Checked;
            s.AutoIndent = cbAutoIndent.Checked;
            s.AutoCloseBrackets = cbAutoClose.Checked;
            s.RestoreTabs = cbRestore.Checked;
            s.RememberWindow = cbRemember.Checked;
            s.AutoSave = cbAutoSave.Checked;
            s.AutoSaveDelaySec = (int)saveDelayNum.Value;
            s.BracketHighlight = cbBracket.Checked;
            s.CheckUpdatesOnStartup = cbUpdates.Checked;
            s.DefaultEol = Math.Max(0, Math.Min(2, eolBox.SelectedIndex));
            s.Normalize();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
