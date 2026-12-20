using System;
using System.Drawing;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Inline find / replace panel docked above the editor.</summary>
    public sealed class FindPanel : Panel
    {
        public readonly PlaceholderBox FindBox = new PlaceholderBox();
        public readonly PlaceholderBox ReplaceBox = new PlaceholderBox();
        private readonly FlatButton prevBtn = new FlatButton();
        private readonly FlatButton nextBtn = new FlatButton();
        private readonly FlatButton caseBtn = new FlatButton();
        private readonly FlatButton wordBtn = new FlatButton();
        private readonly FlatButton regexBtn = new FlatButton();
        private readonly FlatButton swapBtn = new FlatButton();
        private readonly FlatButton closeBtn = new FlatButton();
        private readonly FlatButton replaceOneBtn = new FlatButton();
        private readonly FlatButton replaceAllBtn = new FlatButton();

        private ThemePalette palette = ThemePalette.Light();
        private bool replaceMode = false;
        private Rectangle countRect = Rectangle.Empty;
        private string countText = "";
        private Color countColor = Color.Gray;
        private readonly ToolTip tips = new ToolTip();

        public bool MatchCase { get { return caseBtn.Checked; } set { caseBtn.Checked = value; } }
        public bool WholeWord { get { return wordBtn.Checked; } set { wordBtn.Checked = value; } }
        public bool RegexMode { get { return regexBtn.Checked; } set { regexBtn.Checked = value; } }
        public bool ReplaceMode { get { return replaceMode; } }
        public string Query { get { return FindBox.Value; } set { FindBox.Value = value; } }
        public string Replacement { get { return ReplaceBox.Value; } set { ReplaceBox.Value = value; } }

        public event Action NextRequested;
        public event Action PrevRequested;
        public event Action ReplaceOneRequested;
        public event Action ReplaceAllRequested;
        public event Action CloseRequested;
        public event Action OptionsChanged;
        public event Action<string> QueryChanged;
        public event Action PreferredHeightChanged;

        public FindPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            AutoScroll = false;

            FindBox.Placeholder = "Find";
            FindBox.IconName = "search";
            ReplaceBox.Placeholder = "Replace with";
            ReplaceBox.IconName = "swap";

            prevBtn.IconName = "up"; nextBtn.IconName = "down"; closeBtn.IconName = "close"; swapBtn.IconName = "swap";
            caseBtn.Text = "Aa"; caseBtn.Font = new Font(Ui.PickUiFont(), 9f, FontStyle.Bold);
            wordBtn.Text = "ab"; wordBtn.Font = new Font(Ui.PickUiFont(), 9f, FontStyle.Bold);
            regexBtn.Text = ".*"; regexBtn.Font = new Font(Ui.PickUiFont(), 9f, FontStyle.Bold);
            caseBtn.Checked = false; wordBtn.Checked = false; regexBtn.Checked = false;

            replaceOneBtn.Text = "Replace"; replaceOneBtn.Subtle = false; replaceOneBtn.Palette = palette;
            replaceAllBtn.Text = "Replace all"; replaceAllBtn.Subtle = false; replaceAllBtn.Palette = palette;

            Controls.Add(FindBox); Controls.Add(ReplaceBox);
            Controls.Add(prevBtn); Controls.Add(nextBtn); Controls.Add(caseBtn); Controls.Add(wordBtn); Controls.Add(regexBtn);
            Controls.Add(swapBtn); Controls.Add(closeBtn); Controls.Add(replaceOneBtn); Controls.Add(replaceAllBtn);

            tips.SetToolTip(prevBtn, "Previous match (Shift+F3)");
            tips.SetToolTip(nextBtn, "Next match (F3)");
            tips.SetToolTip(caseBtn, "Match case");
            tips.SetToolTip(wordBtn, "Match whole word");
            tips.SetToolTip(regexBtn, "Use regular expression");
            tips.SetToolTip(swapBtn, "Toggle replace");
            tips.SetToolTip(closeBtn, "Close (Esc)");
            tips.SetToolTip(replaceOneBtn, "Replace this match");
            tips.SetToolTip(replaceAllBtn, "Replace all matches");

            prevBtn.Click += delegate { if (PrevRequested != null) PrevRequested(); };
            nextBtn.Click += delegate { if (NextRequested != null) NextRequested(); };
            closeBtn.Click += delegate { if (CloseRequested != null) CloseRequested(); };
            swapBtn.Click += delegate { SetReplaceMode(!replaceMode); };
            replaceOneBtn.Click += delegate { if (ReplaceOneRequested != null) ReplaceOneRequested(); };
            replaceAllBtn.Click += delegate { if (ReplaceAllRequested != null) ReplaceAllRequested(); };
            caseBtn.Click += delegate { OptionsChanged(); };
            wordBtn.Click += delegate { OptionsChanged(); };
            regexBtn.Click += delegate { OptionsChanged(); };

            FindBox.TextChangedEx += delegate { if (QueryChanged != null) QueryChanged(Query); };
            FindBox.KeyDownEx += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true; e.SuppressKeyPress = true;
                    if ((Control.ModifierKeys & Keys.Shift) != 0) { if (PrevRequested != null) PrevRequested(); }
                    else { if (NextRequested != null) NextRequested(); }
                }
                else if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; if (CloseRequested != null) CloseRequested(); }
            };
            ReplaceBox.KeyDownEx += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true; e.SuppressKeyPress = true;
                    if ((Control.ModifierKeys & Keys.Control) != 0) { if (ReplaceAllRequested != null) ReplaceAllRequested(); }
                    else { if (ReplaceOneRequested != null) ReplaceOneRequested(); }
                }
                else if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; if (CloseRequested != null) CloseRequested(); }
            };

            ApplyPalette();
        }

        public void ApplyPalette()
        {
            ThemePalette p = palette;
            BackColor = p.FindBg;
            FindBox.SetPalette(p); ReplaceBox.SetPalette(p);
            FindBox.BackColor = p.FindBg; ReplaceBox.BackColor = p.FindBg;
            ReplaceBox.Placeholder = "Replace with";
            foreach (FlatButton b in new FlatButton[] { prevBtn, nextBtn, caseBtn, wordBtn, regexBtn, swapBtn, closeBtn, replaceOneBtn, replaceAllBtn })
            {
                b.Palette = p;
                b.BackColor = p.FindBg;
                b.ForeColor = p.Text;
            }
            countColor = p.CountText;
            Invalidate(true);
        }

        public void SetPalette(ThemePalette p)
        {
            palette = p;
            ApplyPalette();
        }

        public void SetCount(string text, Color color)
        {
            countText = text ?? "";
            countColor = color;
            Invalidate();
        }

        public void ClearCount() { SetCount("", palette.CountText); }

        public void SetReplaceMode(bool on)
        {
            replaceMode = on;
            swapBtn.Checked = on;
            PerformLayout();
            Invalidate(true);
            if (PreferredHeightChanged != null) PreferredHeightChanged();
        }

        public void PrepareOpen(bool replace, string initialQuery)
        {
            replaceMode = replace;
            swapBtn.Checked = replace;
            if (!string.IsNullOrEmpty(initialQuery)) FindBox.Value = initialQuery;
            PerformLayout();
            Invalidate(true);
            FindBox.FocusInput();
        }

        public void FocusFind() { FindBox.FocusInput(); }
        public void FocusReplace() { ReplaceBox.FocusInput(); }
        public bool FocusInFindPanel { get { return FindBox.Input.Focused || ReplaceBox.Input.Focused || ContainsFocus; } }

        public int PreferredPanelHeight { get { return Ui.S(10) + Ui.S(32) + (replaceMode ? Ui.S(8) + Ui.S(32) : 0) + Ui.S(10); } }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int pad = Ui.S(10);
            int btn = Ui.S(30);
            int gap = Ui.S(2);
            int rowH = Ui.S(32);
            int y1 = pad;
            int right = Width - pad;

            // right-aligned icon/toggle buttons on row 1: ... prev, next | Aa, ab, .* | swap | close
            int x = right;
            closeBtn.SetBounds(x - btn, y1, btn, rowH); x -= btn + gap;
            swapBtn.SetBounds(x - btn, y1, btn, rowH); x -= btn + Ui.S(8);
            regexBtn.SetBounds(x - btn, y1, btn, rowH); x -= btn + gap;
            wordBtn.SetBounds(x - btn, y1, btn, rowH); x -= btn + gap;
            caseBtn.SetBounds(x - btn, y1, btn, rowH); x -= btn + Ui.S(8);
            nextBtn.SetBounds(x - btn, y1, btn, rowH); x -= btn + gap;
            prevBtn.SetBounds(x - btn, y1, btn, rowH); x -= btn + Ui.S(6);

            nextBtn.Visible = true;
            int countW = Ui.S(84);
            countRect = new Rectangle(x - countW, y1, countW, rowH);
            int fieldLeft = pad;
            int fieldRight = countRect.Left - Ui.S(4);
            FindBox.SetBounds(fieldLeft, y1, Math.Max(Ui.S(80), fieldRight - fieldLeft), rowH);
            FindBox.LayoutInput();

            bool showReplace = replaceMode;
            ReplaceBox.Visible = showReplace;
            replaceOneBtn.Visible = showReplace;
            replaceAllBtn.Visible = showReplace;
            if (showReplace)
            {
                int y2 = pad + rowH + Ui.S(8);
                int raW = Ui.S(92), rW = Ui.S(78);
                int bx = right;
                replaceAllBtn.SetBounds(bx - raW, y2, raW, rowH); bx -= raW + Ui.S(6);
                replaceOneBtn.SetBounds(bx - rW, y2, rW, rowH); bx -= rW + Ui.S(6);
                ReplaceBox.SetBounds(fieldLeft, y2, Math.Max(Ui.S(80), bx - fieldLeft), rowH);
                ReplaceBox.LayoutInput();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = palette;
            using (SolidBrush b = new SolidBrush(p.FindBg)) g.FillRectangle(b, ClientRectangle);
            using (Pen pen = new Pen(p.Border, 1f)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            if (!string.IsNullOrEmpty(countText) && !countRect.IsEmpty)
            {
                TextRenderer.DrawText(g, countText, Font, countRect, countColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }
    }
}
