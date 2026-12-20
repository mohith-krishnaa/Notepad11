using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Vector icons drawn with GDI+ (no external assets, crisp at any DPI).</summary>
    public static class Icons
    {
        public static void Draw(Graphics g, string name, RectangleF r, Color color, float stroke)
        {
            if (string.IsNullOrEmpty(name)) return;
            float pad = r.Width * 0.16f;
            RectangleF a = new RectangleF(r.X + pad, r.Y + pad, r.Width - pad * 2, r.Height - pad * 2);
            float x0 = a.Left, y0 = a.Top, x1 = a.Right, y1 = a.Bottom;
            float cx = a.Left + a.Width / 2, cy = a.Top + a.Height / 2;
            float w = a.Width, h = a.Height;

            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(color, stroke))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                switch (name)
                {
                    case "plus":
                        g.DrawLine(pen, cx, y0, cx, y1);
                        g.DrawLine(pen, x0, cy, x1, cy);
                        break;
                    case "close":
                        g.DrawLine(pen, x0, y0, x1, y1);
                        g.DrawLine(pen, x1, y0, x0, y1);
                        break;
                    case "search":
                        g.DrawEllipse(pen, x0, y0, w * 0.68f, h * 0.68f);
                        g.DrawLine(pen, x0 + w * 0.58f, y0 + h * 0.58f, x1, y1);
                        break;
                    case "up":
                        g.DrawLine(pen, x0, cy + h * 0.16f, cx, cy - h * 0.24f);
                        g.DrawLine(pen, cx, cy - h * 0.24f, x1, cy + h * 0.16f);
                        break;
                    case "down":
                        g.DrawLine(pen, x0, cy - h * 0.16f, cx, cy + h * 0.24f);
                        g.DrawLine(pen, cx, cy + h * 0.24f, x1, cy - h * 0.16f);
                        break;
                    case "swap":
                        g.DrawLine(pen, x0, y0 + h * 0.28f, x1, y0 + h * 0.28f);
                        g.DrawLine(pen, x0 + w * 0.22f, y0, x0, y0 + h * 0.28f);
                        g.DrawLine(pen, x0, y0 + h * 0.28f, x0 + w * 0.22f, y0 + h * 0.56f);
                        g.DrawLine(pen, x1, y1 - h * 0.28f, x0, y1 - h * 0.28f);
                        g.DrawLine(pen, x1 - w * 0.22f, y1, x1, y1 - h * 0.28f);
                        g.DrawLine(pen, x1, y1 - h * 0.28f, x1 - w * 0.22f, y1 - h * 0.56f);
                        break;
                    case "gear":
                        g.DrawEllipse(pen, cx - w * 0.2f, cy - h * 0.2f, w * 0.4f, h * 0.4f);
                        g.DrawEllipse(pen, cx - w * 0.36f, cy - h * 0.36f, w * 0.72f, h * 0.72f);
                        for (int i = 0; i < 8; i++)
                        {
                            double ang = i * Math.PI / 4.0;
                            float c = (float)Math.Cos(ang), s = (float)Math.Sin(ang);
                            g.DrawLine(pen, cx + c * w * 0.36f, cy + s * h * 0.36f, cx + c * w * 0.5f, cy + s * h * 0.5f);
                        }
                        break;
                    case "check":
                        g.DrawLine(pen, x0, cy, cx - w * 0.05f, y1 - h * 0.08f);
                        g.DrawLine(pen, cx - w * 0.05f, y1 - h * 0.08f, x1, y0 + h * 0.1f);
                        break;
                    case "warning":
                        g.DrawPolygon(pen, new PointF[] { new PointF(cx, y0), new PointF(x1, y1), new PointF(x0, y1) });
                        g.DrawLine(pen, cx, y0 + h * 0.38f, cx, y0 + h * 0.66f);
                        g.DrawEllipse(pen, cx - stroke * 0.5f, y1 - h * 0.2f, stroke, stroke);
                        break;
                    case "file":
                        g.DrawRectangle(pen, x0 + w * 0.06f, y0, w * 0.62f, h);
                        g.DrawLine(pen, x0 + w * 0.6f, y0 + h * 0.07f, x0 + w * 0.68f, y0 + h * 0.07f);
                        g.DrawLine(pen, x0 + w * 0.86f, y0 + h * 0.2f, x0 + w * 0.3f, y0 + h * 0.2f);
                        break;
                    case "dots":
                        using (SolidBrush b = new SolidBrush(color))
                        {
                            float d = stroke * 1.2f;
                            g.FillEllipse(b, cx - d * 2f - d / 2, cy - d / 2, d, d);
                            g.FillEllipse(b, cx - d / 2, cy - d / 2, d, d);
                            g.FillEllipse(b, cx + d * 2f - d / 2, cy - d / 2, d, d);
                        }
                        break;
                }
            }
            g.SmoothingMode = old;
        }
    }

    /// <summary>Lightweight owner-drawn button used across the find panel, menu bar and dialogs.</summary>
    public class FlatButton : Control
    {
        public ThemePalette Palette = ThemePalette.Light();
        public string IconName = null;
        public bool Checked = false;
        public bool Accent = false;
        public bool Subtle = true;
        public int Radius = 4;
        public bool Bold = false;
        private bool hover, down, isDefault;

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = new Font(Ui.PickUiFont(), 9f);
        }

        public bool IsDefault { get { return isDefault; } set { isDefault = value; Invalidate(); } }

        public void SetPalette(ThemePalette p) { Palette = p; Invalidate(); }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = down; down = false; Invalidate();
            if (was && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Enter) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            g.Clear(Parent != null ? Parent.BackColor : p.WindowBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg;
            Color fg;
            if (Accent)
            {
                bg = down ? Ui.Blend(p.Accent, Color.Black, 0.12f) : (hover ? p.AccentHover : p.Accent);
                fg = p.AccentFg;
            }
            else if (Checked)
            {
                bg = down ? Ui.Blend(p.Accent, p.WindowBg, 0.55f) : Ui.Blend(p.Accent, p.WindowBg, 0.72f);
                fg = p.IsDark ? p.Text : p.Text;
            }
            else
            {
                bg = down ? p.Pressed : (hover ? p.Hover : (Subtle ? Color.Transparent : p.ButtonBg));
                fg = p.Text;
            }
            if (!Enabled) fg = p.MenuDisabled;

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (bg.A > 0)
            {
                using (GraphicsPath path = Ui.RoundedRect(r, Ui.S(Radius)))
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, path);
                if (!Subtle && !Accent && !Checked)
                {
                    using (GraphicsPath path = Ui.RoundedRect(r, Ui.S(Radius)))
                    using (Pen pen = new Pen(p.InputBorder, 1f)) g.DrawPath(pen, path);
                }
            }
            if (Checked && !Accent)
            {
                using (GraphicsPath path = Ui.RoundedRect(r, Ui.S(Radius)))
                using (Pen pen = new Pen(p.Accent, Ui.S(1f))) g.DrawPath(pen, path);
            }
            if (Focused && ShowFocusCues)
            {
                Rectangle fr = Rectangle.Inflate(r, -1, -1);
                using (GraphicsPath path = Ui.RoundedRect(fr, Ui.S(Radius)))
                using (Pen pen = new Pen(Accent || IsDefault ? p.Accent : p.TextMuted, 1f)) { pen.DashStyle = DashStyle.Dot; g.DrawPath(pen, path); }
            }

            bool hasText = !string.IsNullOrEmpty(Text);
            bool hasIcon = !string.IsNullOrEmpty(IconName);

            if (hasIcon && !hasText)
            {
                float s = Math.Min(Width, Height) * 0.52f;
                s = Math.Max(s, Ui.S(10f));
                RectangleF ir = new RectangleF((Width - s) / 2f, (Height - s) / 2f, s, s);
                Icons.Draw(g, IconName, ir, fg, Ui.S(1.5f));
            }
            else if (hasIcon && hasText)
            {
                float s = Ui.S(14f);
                Size ts = TextRenderer.MeasureText(g, Text, Font, new Size(1000, 100), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                float gap = Ui.S(6f);
                float total = s + gap + ts.Width;
                float x = (Width - total) / 2f;
                Icons.Draw(g, IconName, new RectangleF(x, (Height - s) / 2f, s, s), fg, Ui.S(1.5f));
                Rectangle tr = new Rectangle((int)Math.Round(x + s + gap), 0, ts.Width + 2, Height);
                TextRenderer.DrawText(g, Text, Font, tr, fg, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            }
            else if (hasText)
            {
                Font f = Bold ? new Font(Font, FontStyle.Bold) : Font;
                try
                {
                    Rectangle tr = new Rectangle(Ui.S(4), 0, Width - Ui.S(8), Height);
                    TextRenderer.DrawText(g, Text, f, tr, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
                finally { if (Bold) f.Dispose(); }
            }
        }
    }

    /// <summary>A borderless text box inside a painted rounded frame with placeholder support.</summary>
    public class PlaceholderBox : Control
    {
        public readonly TextBox Input;
        public ThemePalette Palette = ThemePalette.Light();
        public string Placeholder = "";
        public string IconName = null;
        private bool focusedBox;

        public event EventHandler TextChangedEx;
        public event KeyEventHandler KeyDownEx;

        public PlaceholderBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Input = new TextBox();
            Input.BorderStyle = BorderStyle.None;
            Input.Multiline = true;
            Input.WordWrap = false;
            Input.AcceptsReturn = false;
            Input.AcceptsTab = false;
            Input.AutoSize = false;
            Input.Font = new Font(Ui.PickUiFont(), 9.5f);
            Input.GotFocus += delegate { focusedBox = true; Invalidate(); };
            Input.LostFocus += delegate { focusedBox = false; Invalidate(); };
            Input.TextChanged += delegate { Invalidate(); if (TextChangedEx != null) TextChangedEx(this, EventArgs.Empty); };
            Input.KeyDown += delegate(object s, KeyEventArgs e) { if (KeyDownEx != null) { KeyDownEx(this, e); if (e.Handled) e.SuppressKeyPress = true; } };
            Input.MouseWheel += delegate(object s, MouseEventArgs e) { OnMouseWheel(e); };
            Controls.Add(Input);
        }

        public string Value { get { return Input.Text; } set { Input.Text = value ?? ""; } }
        public void FocusInput() { Input.Focus(); Input.SelectAll(); }
        public TextBox TextBox { get { return Input; } }

        public void SetPalette(ThemePalette p)
        {
            Palette = p;
            BackColor = p.InputBg;
            Input.BackColor = p.InputBg;
            Input.ForeColor = p.InputFg;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutInput();
        }

        public void LayoutInput()
        {
            int left = Ui.S(10) + (string.IsNullOrEmpty(IconName) ? 0 : Ui.S(12));
            int right = Ui.S(8);
            int h = Input.PreferredHeight + Ui.S(2);
            Input.SetBounds(left, Math.Max(0, (Height - h) / 2), Math.Max(10, Width - left - right), h);
        }

        protected override void OnMouseDown(MouseEventArgs e) { Input.Focus(); base.OnMouseDown(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            g.Clear(Parent != null ? Parent.BackColor : p.FindBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Ui.RoundedRect(r, Ui.S(4)))
            using (SolidBrush b = new SolidBrush(p.InputBg)) g.FillPath(b, path);
            using (GraphicsPath path = Ui.RoundedRect(r, Ui.S(4)))
            using (Pen pen = new Pen(focusedBox ? p.Accent : p.InputBorder, focusedBox ? Ui.S(1.6f) : 1f)) g.DrawPath(pen, path);
            if (!string.IsNullOrEmpty(IconName))
            {
                float s = Ui.S(13);
                Icons.Draw(g, IconName, new RectangleF(Ui.S(8), (Height - s) / 2f, s, s), p.TextMuted, Ui.S(1.4f));
            }
            if (Input.TextLength == 0 && !string.IsNullOrEmpty(Placeholder))
            {
                Rectangle tr = new Rectangle(Input.Left + 1, 0, Width - Input.Left - Ui.S(6), Height);
                TextRenderer.DrawText(g, Placeholder, Input.Font, tr, p.Placeholder, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
    }

    // =====================================================================================
    //  Menus
    // =====================================================================================

    public sealed class MenuEntry
    {
        public string Text = "";
        public string Shortcut = "";
        public Action OnClick;
        public bool IsSeparator;
        public bool IsLabel;
        public Func<bool> Checked;
        public Func<bool> Enabled;

        public static MenuEntry Sep() { return new MenuEntry { IsSeparator = true }; }
        public static MenuEntry Label(string text) { return new MenuEntry { Text = text, IsLabel = true }; }
        public static MenuEntry Item(string text, string shortcut, Action action)
        {
            return new MenuEntry { Text = text, Shortcut = shortcut ?? "", OnClick = action };
        }
        public static MenuEntry Check(string text, string shortcut, Func<bool> isChecked, Action action)
        {
            return new MenuEntry { Text = text, Shortcut = shortcut ?? "", Checked = isChecked, OnClick = action };
        }
        public static MenuEntry Radio(string text, Func<bool> isChecked, Action action)
        {
            return new MenuEntry { Text = text, Checked = isChecked, OnClick = action };
        }
    }

    public sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemePalette p;
        public ThemePalette Palette { get { return p; } }

        public ThemedMenuRenderer(ThemePalette palette)
            : base(new ThemedColorTable(palette))
        {
            p = palette;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(p.MenuBg)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle r = new Rectangle(0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
            using (Pen pen = new Pen(p.MenuBorder, 1f)) e.Graphics.DrawRectangle(pen, r);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed) return;
            Rectangle r = new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height);
            using (SolidBrush b = new SolidBrush(e.Item.Enabled ? p.MenuHover : p.MenuBg)) e.Graphics.FillRectangle(b, r);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (!e.Item.Enabled) e.TextColor = p.MenuDisabled;
            else if (e.Item.IsOnDropDown && e.TextColor == SystemColors.ControlText) e.TextColor = p.MenuText;
            else if (!e.Item.IsOnDropDown) e.TextColor = p.MenuText;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Rectangle r = e.Item.Bounds;
            using (Pen pen = new Pen(p.MenuBorder, 1f))
            {
                int y = r.Top + r.Height / 2;
                e.Graphics.DrawLine(pen, r.Left + Ui.S(8), y, r.Right - Ui.S(8), y);
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            float s = Ui.S(12f);
            RectangleF ir = new RectangleF(r.Left + (r.Width - s) / 2f, r.Top + (r.Height - s) / 2f, s, s);
            Icons.Draw(e.Graphics, "check", ir, p.Accent, Ui.S(1.8f));
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = p.MenuText;
            base.OnRenderArrow(e);
        }
    }

    public sealed class ThemedColorTable : ProfessionalColorTable
    {
        private readonly ThemePalette p;
        public ThemedColorTable(ThemePalette palette)
        {
            p = palette;
            UseSystemColors = false;
        }
        public override Color ToolStripDropDownBackground { get { return p.MenuBg; } }
        public override Color MenuBorder { get { return p.MenuBorder; } }
        public override Color MenuItemBorder { get { return p.MenuHover; } }
        public override Color MenuItemSelected { get { return p.MenuHover; } }
        public override Color ImageMarginGradientBegin { get { return p.MenuBg; } }
        public override Color ImageMarginGradientMiddle { get { return p.MenuBg; } }
        public override Color ImageMarginGradientEnd { get { return p.MenuBg; } }
        public override Color MenuItemSelectedGradientBegin { get { return p.MenuHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return p.MenuHover; } }
        public override Color MenuItemPressedGradientBegin { get { return p.MenuHover; } }
        public override Color MenuItemPressedGradientEnd { get { return p.MenuHover; } }
        public override Color SeparatorDark { get { return p.MenuBorder; } }
        public override Color SeparatorLight { get { return p.MenuBorder; } }
    }

    /// <summary>Creates themed popup menus (used by the menu bar and the status bar).</summary>
    public static class MenuPopup
    {
        public static ContextMenuStrip Create(ThemePalette p, IEnumerable<MenuEntry> entries, Action afterClose)
        {
            return Create(p, entries, afterClose, null);
        }

        public static ContextMenuStrip Create(ThemePalette p, IEnumerable<MenuEntry> entries, Action afterClose, Control invokeOn)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ThemedMenuRenderer(p);
            menu.BackColor = p.MenuBg;
            menu.ForeColor = p.MenuText;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            menu.Padding = new Padding(0, Ui.S(4), 0, Ui.S(4));
            menu.Font = new Font(Ui.PickUiFont(), 9.25f);
            menu.DropShadowEnabled = true;

            foreach (MenuEntry me in entries)
            {
                if (me.IsSeparator)
                {
                    ToolStripSeparator sep = new ToolStripSeparator();
                    sep.AutoSize = false;
                    sep.Height = Ui.S(9);
                    menu.Items.Add(sep);
                    continue;
                }
                if (me.IsLabel)
                {
                    ToolStripLabel lbl = new ToolStripLabel(me.Text);
                    lbl.ForeColor = p.MenuDisabled;
                    lbl.Font = new Font(menu.Font, FontStyle.Bold);
                    lbl.Margin = new Padding(Ui.S(4), Ui.S(2), 0, Ui.S(1));
                    menu.Items.Add(lbl);
                    continue;
                }
                ToolStripMenuItem item = new ToolStripMenuItem(me.Text);
                item.ForeColor = p.MenuText;
                item.ShortcutKeyDisplayString = string.IsNullOrEmpty(me.Shortcut) ? null : me.Shortcut;
                item.Padding = new Padding(Ui.S(2), Ui.S(3), Ui.S(2), Ui.S(3));
                if (me.Checked != null) item.Checked = me.Checked();
                if (me.Enabled != null) item.Enabled = me.Enabled();
                MenuEntry captured = me;
                item.Click += delegate { if (captured.OnClick != null) captured.OnClick(); };
                menu.Items.Add(item);
            }

            if (afterClose != null)
            {
                menu.Closed += delegate
                {
                    // let the click that dismissed the menu finish before running follow-up work
                    try
                    {
                        if (invokeOn != null && invokeOn.IsHandleCreated && invokeOn.Visible)
                            invokeOn.BeginInvoke(afterClose);
                        else afterClose();
                    }
                    catch { }
                };
            }
            return menu;
        }

        public static void ShowAt(Control owner, ThemePalette p, IEnumerable<MenuEntry> entries, Point location, Action afterClose)
        {
            ContextMenuStrip menu = Create(p, entries, afterClose, owner);
            menu.Show(owner, location);
        }
    }

    /// <summary>Owner-drawn application menu bar that opens themed popup menus.</summary>
    public sealed class MenuBarControl : Control
    {
        private sealed class TopMenu { public string Title; public char Mnemonic; public Rectangle Bounds; }

        public ThemePalette Palette = ThemePalette.Light();
        public Func<int, List<MenuEntry>> BuildMenu;
        public Action AfterMenuClosed;
        private readonly List<TopMenu> menus = new List<TopMenu>();
        private int hoverIndex = -1;
        private int focusIndex = -1;
        private int openIndex = -1;
        private ContextMenuStrip openMenu;

        public MenuBarControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Font = new Font(Ui.PickUiFont(), 9.25f);
            BackColor = Palette.MenuBg;
            SetMenus(new string[] { "&File", "&Edit", "&View", "F&ormat", "&Language", "&Help" });
        }

        public void SetMenus(string[] titles)
        {
            menus.Clear();
            foreach (string t in titles)
            {
                TopMenu tm = new TopMenu();
                tm.Title = t.Replace("&", "");
                int amp = t.IndexOf('&');
                tm.Mnemonic = (amp >= 0 && amp + 1 < t.Length) ? char.ToUpperInvariant(t[amp + 1]) : '\0';
                menus.Add(tm);
            }
            LayoutMenus();
        }

        public void SetPalette(ThemePalette p)
        {
            Palette = p;
            BackColor = p.MenuBg;
            Invalidate();
        }

        private void LayoutMenus()
        {
            int x = Ui.S(4);
            using (Graphics g = CreateGraphics())
            {
                foreach (TopMenu m in menus)
                {
                    Size sz = TextRenderer.MeasureText(g, m.Title, Font, new Size(1000, 100), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    int w = sz.Width + Ui.S(22);
                    m.Bounds = new Rectangle(x, Ui.S(2), w, Height - Ui.S(4));
                    x += w;
                }
            }
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutMenus(); }

        public int MnemonicIndex(char ch)
        {
            ch = char.ToUpperInvariant(ch);
            for (int i = 0; i < menus.Count; i++) if (menus[i].Mnemonic == ch) return i;
            return -1;
        }

        public bool OpenByMnemonic(char ch)
        {
            int idx = MnemonicIndex(ch);
            if (idx < 0) return false;
            OpenMenu(idx);
            return true;
        }

        public bool IsMenuOpen { get { return openIndex >= 0; } }
        public bool IsPopupOpen { get { return openMenu != null && openMenu.Visible; } }

        public void CloseMenu()
        {
            if (openMenu != null) openMenu.Close();
        }

        public void OpenMenu(int index)
        {
            if (index < 0 || index >= menus.Count) return;
            if (openMenu != null)
            {
                ContextMenuStrip old = openMenu;
                openMenu = null;
                old.Close();
            }
            List<MenuEntry> entries = BuildMenu != null ? BuildMenu(index) : new List<MenuEntry>();
            ContextMenuStrip menu = null;
            menu = MenuPopup.Create(Palette, entries, delegate
            {
                openIndex = -1;
                if (openMenu == menu) openMenu = null;
                Invalidate();
                if (AfterMenuClosed != null) AfterMenuClosed();
            }, this);
            openMenu = menu;
            openIndex = index;
            Focus();
            Invalidate();
            Rectangle b = menus[index].Bounds;
            menu.Show(this, new Point(b.Left, Height));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTest(e.Location);
            if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

        private int HitTest(Point pt)
        {
            for (int i = 0; i < menus.Count; i++) if (menus[i].Bounds.Contains(pt)) return i;
            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int idx = HitTest(e.Location);
            if (e.Button == MouseButtons.Left && idx >= 0) OpenMenu(idx);
            base.OnMouseDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { if (focusIndex < 0) focusIndex = 0; Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { focusIndex = -1; Invalidate(); base.OnLostFocus(e); }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Left || k == Keys.Right || k == Keys.Down || k == Keys.Up || k == Keys.Enter || k == Keys.Escape) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { focusIndex = (focusIndex - 1 + menus.Count) % menus.Count; Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Right) { focusIndex = (focusIndex + 1) % menus.Count; Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OpenMenu(focusIndex >= 0 ? focusIndex : 0); e.Handled = true; }
            else if (e.KeyCode == Keys.Escape) { if (AfterMenuClosed != null) AfterMenuClosed(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            using (SolidBrush b = new SolidBrush(p.MenuBg)) g.FillRectangle(b, ClientRectangle);
            using (Pen pen = new Pen(p.Border, 1f)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            for (int i = 0; i < menus.Count; i++)
            {
                TopMenu m = menus[i];
                bool highlight = i == openIndex || i == hoverIndex || (Focused && i == focusIndex);
                if (highlight)
                {
                    using (SolidBrush b = new SolidBrush(p.MenuHover)) g.FillRectangle(b, m.Bounds);
                }
                Rectangle tr = new Rectangle(m.Bounds.X, m.Bounds.Y, m.Bounds.Width, m.Bounds.Height - 1);
                TextRenderer.DrawText(g, m.Title, Font, tr, p.MenuText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
        }
    }

    /// <summary>Small transient message shown near the bottom of the window.</summary>
    public sealed class Toast : Control
    {
        private readonly Timer timer = new Timer();
        private string message = "";
        public ThemePalette Palette = ThemePalette.Light();

        public Toast()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Visible = false;
            TabStop = false;
            Font = new Font(Ui.PickUiFont(), 9.25f);
            timer.Interval = 2300;
            timer.Tick += delegate { timer.Stop(); Visible = false; };
        }

        public void SetPalette(ThemePalette p)
        {
            Palette = p;
            if (Parent != null) BackColor = Parent.BackColor;
            Invalidate();
        }

        public void ShowMessage(string text, Rectangle hostBounds, ThemePalette p)
        {
            Palette = p;
            message = text ?? "";
            using (Graphics g = CreateGraphics())
            {
                Size sz = TextRenderer.MeasureText(g, message, Font, new Size(Ui.S(520), 100), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int w = Math.Min(hostBounds.Width - Ui.S(24), sz.Width + Ui.S(36));
                int h = Ui.S(32);
                int x = hostBounds.X + (hostBounds.Width - w) / 2;
                int y = hostBounds.Bottom - h - Ui.S(26);
                Bounds = new Rectangle(x, y, w, h);
            }
            Visible = true;
            BringToFront();
            Invalidate();
            timer.Stop();
            timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Palette.WindowBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Ui.RoundedRect(r, Ui.S(6)))
            using (SolidBrush b = new SolidBrush(Palette.ToastBg)) g.FillPath(b, path);
            TextRenderer.DrawText(g, message, Font, r, Palette.ToastText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
