using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Owner-drawn document tab strip with close buttons, scrolling, and a "+" button.</summary>
    public sealed class TabStrip : Control
    {
        public sealed class TabInfo
        {
            public string Title = "";
            public bool Dirty;
        }

        public ThemePalette Palette = ThemePalette.Light();
        public int ActiveIndex = -1;

        public event Action<int> TabClicked;
        public event Action<int> TabCloseClicked;
        public event Action<int> TabMiddleClicked;
        public event Action<int, Point> TabContextRequested;
        public event Action NewTabClicked;

        private readonly List<TabInfo> tabs = new List<TabInfo>();
        private readonly List<Rectangle> rects = new List<Rectangle>();
        private readonly List<Rectangle> closeRects = new List<Rectangle>();
        private Rectangle plusRect;
        private int scroll = 0;
        private int hoverTab = -1;
        private int hoverClose = -1;
        private bool hoverPlus = false;
        private int contentRight = 0;

        public TabStrip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = new Font(Ui.PickUiFont(), 9.25f);
            Height = Ui.S(38);
        }

        public void SetPalette(ThemePalette p)
        {
            Palette = p;
            BackColor = p.WindowBg;
            Invalidate();
        }

        public void SetTabs(List<TabInfo> items, int active)
        {
            tabs.Clear();
            if (items != null) tabs.AddRange(items);
            ActiveIndex = active;
            EnsureActiveVisible();
            Invalidate();
        }

        public void RefreshTabs()
        {
            Invalidate();
        }

        private int MeasureTabWidth(Graphics g, TabInfo t)
        {
            Size sz = TextRenderer.MeasureText(g, string.IsNullOrEmpty(t.Title) ? "Untitled" : t.Title, Font, new Size(4000, 100), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int w = sz.Width + Ui.S(14) + Ui.S(24) + (t.Dirty ? Ui.S(14) : 0) + Ui.S(8);
            return Math.Max(Ui.S(92), Math.Min(Ui.S(216), w));
        }

        private int TopGap { get { return Ui.S(4); } }
        private int SideInset { get { return Ui.S(6); } }

        private void LayoutTabs(Graphics g)
        {
            rects.Clear(); closeRects.Clear();
            int x = SideInset - scroll;
            int tabH = Height - TopGap;
            for (int i = 0; i < tabs.Count; i++)
            {
                int w = MeasureTabWidth(g, tabs[i]);
                Rectangle r = new Rectangle(x, TopGap, w, tabH);
                rects.Add(r);
                closeRects.Add(new Rectangle(r.Right - Ui.S(26), r.Top + (tabH - Ui.S(22)) / 2, Ui.S(22), Ui.S(22)));
                x += w;
            }
            int pw = Ui.S(32);
            plusRect = new Rectangle(x + Ui.S(2), TopGap + Ui.S(2), pw, tabH - Ui.S(4));
            contentRight = x + Ui.S(2) + pw;
        }

        public void EnsureActiveVisible()
        {
            if (tabs.Count == 0) { scroll = 0; return; }
            using (Graphics g = CreateGraphics())
            {
                int keepScroll = scroll;
                scroll = 0;
                LayoutTabs(g);
                int availRight = Width - SideInset;
                if (ActiveIndex >= 0 && ActiveIndex < rects.Count)
                {
                    Rectangle ar = rects[ActiveIndex];
                    if (ar.Left < 0) scroll = Math.Max(0, ar.Left - SideInset + keepScroll);
                    else if (ar.Right > availRight) scroll = keepScroll + (ar.Right - availRight);
                    else scroll = keepScroll;
                }
                else scroll = keepScroll;
                ClampScroll(g);
            }
        }

        private void ClampScroll(Graphics g)
        {
            scroll = 0; LayoutTabs(g);
            int maxScroll = Math.Max(0, contentRight + SideInset - Width);
            scroll = Math.Max(0, Math.Min(maxScroll, scroll));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            EnsureActiveVisible();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            using (Graphics g = CreateGraphics())
            {
                int before = scroll;
                scroll += (e.Delta > 0 ? -1 : 1) * Ui.S(64);
                ClampScroll(g);
                if (before != scroll) Invalidate();
            }
            base.OnMouseWheel(e);
        }

        private GraphicsPath TabPath(Rectangle r, int radius, bool topOnly)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { path.AddRectangle(r); return path; }
            if (topOnly)
            {
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddLine(r.X + d, r.Y, r.Right - d, r.Y);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddLine(r.Right, r.Y + d, r.Right, r.Bottom);
                path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
                path.CloseFigure();
            }
            else return Ui.RoundedRect(r, radius);
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            using (SolidBrush b = new SolidBrush(p.WindowBg)) g.FillRectangle(b, ClientRectangle);
            LayoutTabs(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int radius = Ui.S(8);

            // inactive tabs first
            for (int i = 0; i < tabs.Count; i++)
            {
                if (i == ActiveIndex) continue;
                DrawTab(g, i, false);
            }

            // plus button
            if (hoverPlus)
            {
                using (GraphicsPath path = Ui.RoundedRect(plusRect, Ui.S(4)))
                using (SolidBrush b = new SolidBrush(p.TabHoverBg)) g.FillPath(b, path);
            }
            float ps = Ui.S(15);
            Icons.Draw(g, "plus", new RectangleF(plusRect.X + (plusRect.Width - ps) / 2f, plusRect.Y + (plusRect.Height - ps) / 2f, ps, ps), p.TabInactiveText, Ui.S(1.5f));

            // subtle separator at the bottom of the strip
            using (Pen pen = new Pen(p.Border, 1f)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

            // active tab above the separator so it visually joins the editor
            if (ActiveIndex >= 0 && ActiveIndex < tabs.Count) DrawTab(g, ActiveIndex, true);
        }

        private void DrawTab(Graphics g, int i, bool active)
        {
            ThemePalette p = Palette;
            TabInfo t = tabs[i];
            Rectangle r = rects[i];
            int radius = Ui.S(8);

            if (active)
            {
                using (GraphicsPath path = TabPath(r, radius, true))
                using (SolidBrush b = new SolidBrush(p.TabActiveBg)) g.FillPath(b, path);
                // accent underline on top edge of the active tab
                using (Pen pen = new Pen(p.Accent, Ui.S(2f)))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    float inset = Ui.S(10);
                    g.DrawLine(pen, r.Left + inset, r.Top + Ui.S(1f), r.Right - inset, r.Top + Ui.S(1f));
                }
            }
            else if (i == hoverTab)
            {
                using (GraphicsPath path = TabPath(r, radius, true))
                using (SolidBrush b = new SolidBrush(p.TabHoverBg)) g.FillPath(b, path);
            }

            Color fg = active ? p.TabActiveText : (i == hoverTab ? p.TabActiveText : p.TabInactiveText);
            int textLeft = r.Left + Ui.S(12);
            int closeW = Ui.S(24);
            int dirtyW = t.Dirty ? Ui.S(14) : 0;
            Rectangle tr = new Rectangle(textLeft, r.Top + 1, r.Width - Ui.S(12) - closeW - Ui.S(4) - dirtyW, r.Height - 2);
            TextRenderer.DrawText(g, string.IsNullOrEmpty(t.Title) ? "Untitled" : t.Title, Font, tr, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (t.Dirty)
            {
                float d = Ui.S(7f);
                float dx = r.Right - closeW - Ui.S(4) - d;
                float dy = r.Top + (r.Height - d) / 2f;
                using (SolidBrush b = new SolidBrush(active ? p.Accent : p.TextMuted)) g.FillEllipse(b, dx, dy, d, d);
            }

            bool showClose = active || i == hoverTab;
            if (showClose)
            {
                Rectangle cr = closeRects[i];
                if (i == hoverClose)
                {
                    using (GraphicsPath path = Ui.RoundedRect(cr, Ui.S(4)))
                    using (SolidBrush b = new SolidBrush(p.Pressed)) g.FillPath(b, path);
                }
                float xs = Ui.S(9f);
                RectangleF xr = new RectangleF(cr.X + (cr.Width - xs) / 2f, cr.Y + (cr.Height - xs) / 2f, xs, xs);
                Icons.Draw(g, "close", xr, i == hoverClose ? p.Text : p.TextMuted, Ui.S(1.4f));
            }
        }

        private void HitTest(Point pt, out int tab, out int close, out bool plus)
        {
            tab = -1; close = -1; plus = plusRect.Contains(pt);
            for (int i = 0; i < rects.Count; i++)
            {
                if (rects[i].Contains(pt))
                {
                    tab = i;
                    if (closeRects[i].Contains(pt)) close = i;
                    break;
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int tab, close; bool plus;
            HitTest(e.Location, out tab, out close, out plus);
            if (tab != hoverTab || close != hoverClose || plus != hoverPlus)
            {
                hoverTab = tab; hoverClose = close; hoverPlus = plus;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverTab = -1; hoverClose = -1; hoverPlus = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int tab, close; bool plus;
            HitTest(e.Location, out tab, out close, out plus);
            if (e.Button == MouseButtons.Left)
            {
                if (plus) { if (NewTabClicked != null) NewTabClicked(); return; }
                if (tab >= 0)
                {
                    if (close == tab) { if (TabCloseClicked != null) TabCloseClicked(tab); return; }
                    if (TabClicked != null) TabClicked(tab);
                }
            }
            else if (e.Button == MouseButtons.Middle)
            {
                if (tab >= 0) { if (TabMiddleClicked != null) TabMiddleClicked(tab); }
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (tab >= 0 && TabContextRequested != null) TabContextRequested(tab, PointToScreen(e.Location));
            }
            base.OnMouseDown(e);
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            Point pt = PointToClient(Control.MousePosition);
            int tab, close; bool plus;
            HitTest(pt, out tab, out close, out plus);
            if (tab < 0 && !plus && NewTabClicked != null) NewTabClicked();
            base.OnDoubleClick(e);
        }
    }

    /// <summary>Owner-drawn status bar with clickable segments.</summary>
    public sealed class StatusBarControl : Control
    {
        public sealed class Item
        {
            public string Text = "";
            public string Tooltip = "";
            public Action OnClick;
            public bool Bold;
            public Item(string text, string tooltip, Action onClick) { Text = text; Tooltip = tooltip ?? ""; OnClick = onClick; }
        }

        public ThemePalette Palette = ThemePalette.Light();
        private readonly List<Item> left = new List<Item>();
        private readonly List<Item> right = new List<Item>();
        private readonly List<Rectangle> leftRects = new List<Rectangle>();
        private readonly List<Rectangle> rightRects = new List<Rectangle>();
        private int hoverLeft = -1;
        private int hoverRight = -1;
        private readonly ToolTip tip = new ToolTip();
        private string lastTip = "";

        public StatusBarControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = new Font(Ui.PickUiFont(), 9f);
            Height = Ui.S(28);
        }

        public void SetPalette(ThemePalette p)
        {
            Palette = p;
            BackColor = p.StatusBg;
            tip.BackColor = p.MenuBg;
            tip.ForeColor = p.MenuText;
            Invalidate();
        }

        public void SetItems(List<Item> leftItems, List<Item> rightItems)
        {
            left.Clear(); right.Clear();
            if (leftItems != null) left.AddRange(leftItems);
            if (rightItems != null) right.AddRange(rightItems);
            Invalidate();
        }

        private void LayoutItems(Graphics g)
        {
            leftRects.Clear(); rightRects.Clear();
            int pad = Ui.S(12);
            int gap = Ui.S(16);
            int x = pad;
            foreach (Item it in left)
            {
                Size sz = TextRenderer.MeasureText(g, it.Text, Font, new Size(4000, 100), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int w = sz.Width + Ui.S(12);
                leftRects.Add(new Rectangle(x, Ui.S(3), w, Height - Ui.S(6)));
                x += w + gap;
            }
            x = Width - pad;
            for (int i = right.Count - 1; i >= 0; i--)
            {
                Item it = right[i];
                Size sz = TextRenderer.MeasureText(g, it.Text, Font, new Size(4000, 100), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int w = sz.Width + Ui.S(16);
                x -= w;
                while (rightRects.Count <= i) rightRects.Add(Rectangle.Empty);
                rightRects[i] = new Rectangle(x, Ui.S(3), w, Height - Ui.S(6));
                x -= Ui.S(2);
            }
        }

        private void DrawItems(Graphics g, List<Item> items, List<Rectangle> rects, int hover, Color fg)
        {
            ThemePalette p = Palette;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < items.Count && i < rects.Count; i++)
            {
                Item it = items[i];
                Rectangle r = rects[i];
                if (it.OnClick != null && i == hover)
                {
                    using (GraphicsPath path = Ui.RoundedRect(r, Ui.S(4)))
                    using (SolidBrush b = new SolidBrush(p.StatusHover)) g.FillPath(b, path);
                }
                Color c = (it.OnClick != null && i == hover) ? p.Text : fg;
                Rectangle tr = new Rectangle(r.X + Ui.S(6), r.Y, r.Width - Ui.S(12), r.Height);
                TextRenderer.DrawText(g, it.Text, Font, tr, c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            using (SolidBrush b = new SolidBrush(p.StatusBg)) g.FillRectangle(b, ClientRectangle);
            using (Pen pen = new Pen(p.Border, 1f)) g.DrawLine(pen, 0, 0, Width, 0);
            LayoutItems(g);
            DrawItems(g, left, leftRects, hoverLeft, p.StatusText);
            DrawItems(g, right, rightRects, hoverRight, p.StatusMuted);
        }

        private void HitTest(Point pt, out int l, out int r)
        {
            l = -1; r = -1;
            for (int i = 0; i < left.Count && i < leftRects.Count; i++)
                if (left[i].OnClick != null && leftRects[i].Contains(pt)) { l = i; break; }
            for (int i = 0; i < right.Count && i < rightRects.Count; i++)
                if (right[i].OnClick != null && rightRects[i].Contains(pt)) { r = i; break; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int l, r; HitTest(e.Location, out l, out r);
            if (l != hoverLeft || r != hoverRight)
            {
                hoverLeft = l; hoverRight = r;
                Cursor = (l >= 0 || r >= 0) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            Item it = l >= 0 ? left[l] : (r >= 0 ? right[r] : null);
            string text = it != null ? it.Tooltip : "";
            if (text != lastTip) { lastTip = text; tip.SetToolTip(this, text); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverLeft = -1; hoverRight = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int l, r; HitTest(e.Location, out l, out r);
            if (e.Button == MouseButtons.Left)
            {
                Item it = l >= 0 ? left[l] : (r >= 0 ? right[r] : null);
                if (it != null && it.OnClick != null) it.OnClick();
            }
            base.OnMouseDown(e);
        }
    }
}
