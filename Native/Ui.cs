using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Small DPI / drawing helpers shared by all custom controls.</summary>
    public static class Ui
    {
        public static float Scale = 1f;
        public static float MonoDpiX = 96f;
        private static HashSet<string> familyNames;

        public static void Init()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Scale = Math.Max(1f, g.DpiX / 96f);
            }
            try
            {
                familyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (InstalledFontCollection ifc = new InstalledFontCollection())
                {
                    foreach (FontFamily ff in ifc.Families) familyNames.Add(ff.Name);
                }
            }
            catch { familyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
        }

        public static int S(int px) { return (int)Math.Round(px * Scale); }
        public static float S(float px) { return px * Scale; }

        public static bool HasFont(string name)
        {
            if (familyNames == null || familyNames.Count == 0) return true;
            return familyNames.Contains(name);
        }

        public static string PickMonoFont()
        {
            string[] prefs = new string[] { "Cascadia Mono", "Cascadia Code", "Consolas", "Lucida Console", "Courier New" };
            foreach (string p in prefs) if (HasFont(p)) return p;
            return FontFamily.GenericMonospace.Name;
        }

        public static string PickUiFont()
        {
            if (HasFont("Segoe UI Variable Text")) return "Segoe UI Variable Text";
            if (HasFont("Segoe UI")) return "Segoe UI";
            return SystemFonts.MessageBoxFont.Name;
        }

        public static Color Hex(string hex)
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 8)
            {
                int a = Convert.ToInt32(hex.Substring(0, 2), 16);
                int r = Convert.ToInt32(hex.Substring(2, 2), 16);
                int g = Convert.ToInt32(hex.Substring(4, 2), 16);
                int b = Convert.ToInt32(hex.Substring(6, 2), 16);
                return Color.FromArgb(a, r, g, b);
            }
            return Color.FromArgb(
                Convert.ToInt32(hex.Substring(0, 2), 16),
                Convert.ToInt32(hex.Substring(2, 2), 16),
                Convert.ToInt32(hex.Substring(4, 2), 16));
        }

        public static Color Blend(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        /// <summary>COLORREF (0x00BBGGRR) used by Scintilla and DWM.</summary>
        public static int ColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0) { path.AddRectangle(r); return path; }
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static string ShortcutText(string s)
        {
            return s ?? "";
        }
    }

    public enum TokenKind
    {
        Default = 0, Comment, Keyword, String, Number, Function, Type, Variable, Constant, Operator,
        Preprocessor, Tag, Attribute, Error, Heading, Emphasis, Strong, Link, Code, ListMarker, Property,
        Count
    }

    public class ThemePalette
    {
        public string Id;
        public bool IsDark;

        // Window chrome
        public Color WindowBg, EditorBg, EditorFg, Text, TextMuted, Border, BorderStrong, Hover, Pressed;
        public Color Accent, AccentHover, AccentFg, Danger;
        public Color TabActiveBg, TabHoverBg, TabActiveText, TabInactiveText;
        public Color MenuBg, MenuBorder, MenuHover, MenuText, MenuDisabled;
        public Color FindBg, InputBg, InputBorder, InputFg, Placeholder, CountText;
        public Color StatusBg, StatusText, StatusMuted, StatusHover;
        public Color DialogBg, ButtonBg, ButtonHover, ToastBg, ToastText;
        public Color SelectionInactive;

        // Editor
        public Color Caret, CaretLineBg, LineNumberFg, LineNumberBg, SelectionBg, SelectionFg;
        public Color IndentGuide, WhitespaceFg, FoldMarkerFg, FoldMarkerBg, FoldMarginBg, BraceFg, BraceBadFg;

        private Color[] tokens;
        private bool[] bold;
        private bool[] italic;

        public Color Token(TokenKind k)
        {
            int i = (int)k;
            if (tokens == null || i < 0 || i >= tokens.Length) return EditorFg;
            return tokens[i];
        }

        public bool IsBold(TokenKind k)
        {
            int i = (int)k;
            return bold != null && i >= 0 && i < bold.Length && bold[i];
        }

        public bool IsItalic(TokenKind k)
        {
            int i = (int)k;
            return italic != null && i >= 0 && i < italic.Length && italic[i];
        }

        private void SetTokens(string[] colorsHex, string boldKinds, string italicKinds)
        {
            int n = (int)TokenKind.Count;
            tokens = new Color[n];
            bold = new bool[n];
            italic = new bool[n];
            for (int i = 0; i < n; i++) tokens[i] = Ui.Hex(colorsHex[i]);
            if (!string.IsNullOrEmpty(boldKinds))
                foreach (char c in boldKinds) bold[(int)KindFromChar(c)] = true;
            if (!string.IsNullOrEmpty(italicKinds))
                foreach (char c in italicKinds) italic[(int)KindFromChar(c)] = true;
        }

        public static TokenKind KindFromChar(char c)
        {
            switch (c)
            {
                case 'C': return TokenKind.Comment;
                case 'K': return TokenKind.Keyword;
                case 'S': return TokenKind.String;
                case 'N': return TokenKind.Number;
                case 'F': return TokenKind.Function;
                case 'T': return TokenKind.Type;
                case 'V': return TokenKind.Variable;
                case 'O': return TokenKind.Operator;
                case 'P': return TokenKind.Preprocessor;
                case 'G': return TokenKind.Tag;
                case 'A': return TokenKind.Attribute;
                case 'E': return TokenKind.Error;
                case 'H': return TokenKind.Heading;
                case 'M': return TokenKind.Emphasis;
                case 'B': return TokenKind.Strong;
                case 'L': return TokenKind.Link;
                case 'X': return TokenKind.Code;
                case 'I': return TokenKind.ListMarker;
                case 'R': return TokenKind.Property;
                case 'c': return TokenKind.Constant;
                default: return TokenKind.Default;
            }
        }

        public static ThemePalette Light()
        {
            ThemePalette p = new ThemePalette();
            p.Id = "light"; p.IsDark = false;
            p.WindowBg = Ui.Hex("#F3F3F3");
            p.EditorBg = Ui.Hex("#FFFFFF");
            p.EditorFg = Ui.Hex("#1F1F1F");
            p.Text = Ui.Hex("#1F1F1F");
            p.TextMuted = Ui.Hex("#6B6B6B");
            p.Border = Ui.Hex("#E3E3E3");
            p.BorderStrong = Ui.Hex("#C6C6C6");
            p.Hover = Ui.Hex("#E9E9E9");
            p.Pressed = Ui.Hex("#DCDCDC");
            p.Accent = Ui.Hex("#005FB8");
            p.AccentHover = Ui.Hex("#1A6FC0");
            p.AccentFg = Ui.Hex("#FFFFFF");
            p.Danger = Ui.Hex("#C42B1C");
            p.TabActiveBg = Ui.Hex("#FFFFFF");
            p.TabHoverBg = Ui.Hex("#E7E7E7");
            p.TabActiveText = Ui.Hex("#1F1F1F");
            p.TabInactiveText = Ui.Hex("#585858");
            p.MenuBg = Ui.Hex("#FBFBFB");
            p.MenuBorder = Ui.Hex("#E0E0E0");
            p.MenuHover = Ui.Hex("#EAEAEA");
            p.MenuText = Ui.Hex("#1F1F1F");
            p.MenuDisabled = Ui.Hex("#A6A6A6");
            p.FindBg = Ui.Hex("#F3F3F3");
            p.InputBg = Ui.Hex("#FFFFFF");
            p.InputBorder = Ui.Hex("#CCCCCC");
            p.InputFg = Ui.Hex("#1F1F1F");
            p.Placeholder = Ui.Hex("#8A8A8A");
            p.CountText = Ui.Hex("#5F5F5F");
            p.StatusBg = Ui.Hex("#F3F3F3");
            p.StatusText = Ui.Hex("#3B3B3B");
            p.StatusMuted = Ui.Hex("#6A6A6A");
            p.StatusHover = Ui.Hex("#E5E5E5");
            p.DialogBg = Ui.Hex("#F3F3F3");
            p.ButtonBg = Ui.Hex("#FFFFFF");
            p.ButtonHover = Ui.Hex("#F5F5F5");
            p.ToastBg = Ui.Hex("#2B2B2B");
            p.ToastText = Ui.Hex("#FFFFFF");
            p.SelectionInactive = Ui.Hex("#E8E8E8");

            p.Caret = Ui.Hex("#000000");
            p.CaretLineBg = Ui.Hex("#F3F7FC");
            p.LineNumberFg = Ui.Hex("#9A9A9A");
            p.LineNumberBg = Ui.Hex("#FFFFFF");
            p.SelectionBg = Ui.Hex("#ADD6FF");
            p.SelectionFg = Ui.Hex("#000000");
            p.IndentGuide = Ui.Hex("#D9D9D9");
            p.WhitespaceFg = Ui.Hex("#B8B8B8");
            p.FoldMarkerFg = Ui.Hex("#6B6B6B");
            p.FoldMarkerBg = Ui.Hex("#FFFFFF");
            p.FoldMarginBg = Ui.Hex("#FFFFFF");
            p.BraceFg = Ui.Hex("#005FB8");
            p.BraceBadFg = Ui.Hex("#CD3131");

            p.SetTokens(new string[] {
                /* Default    */ "#1F1F1F",
                /* Comment    */ "#008000",
                /* Keyword    */ "#0000CC",
                /* String     */ "#A31515",
                /* Number     */ "#098658",
                /* Function   */ "#795E26",
                /* Type       */ "#267F99",
                /* Variable   */ "#001080",
                /* Constant   */ "#0070C1",
                /* Operator   */ "#6F42C1",
                /* Preproc    */ "#808000",
                /* Tag        */ "#800000",
                /* Attribute  */ "#C50000",
                /* Error      */ "#CD3131",
                /* Heading    */ "#1F4E79",
                /* Emphasis   */ "#795E26",
                /* Strong     */ "#1F4E79",
                /* Link       */ "#0563C1",
                /* Code       */ "#A31515",
                /* ListMarker */ "#800000",
                /* Property   */ "#0451A5"
            }, "KHBL", "M");
            return p;
        }

        public static ThemePalette Dark()
        {
            ThemePalette p = new ThemePalette();
            p.Id = "dark"; p.IsDark = true;
            p.WindowBg = Ui.Hex("#202020");
            p.EditorBg = Ui.Hex("#1F1F1F");
            p.EditorFg = Ui.Hex("#D4D4D4");
            p.Text = Ui.Hex("#FFFFFF");
            p.TextMuted = Ui.Hex("#A6A6A6");
            p.Border = Ui.Hex("#383838");
            p.BorderStrong = Ui.Hex("#565656");
            p.Hover = Ui.Hex("#2E2E2E");
            p.Pressed = Ui.Hex("#3A3A3A");
            p.Accent = Ui.Hex("#60CDFF");
            p.AccentHover = Ui.Hex("#7CD7FF");
            p.AccentFg = Ui.Hex("#000000");
            p.Danger = Ui.Hex("#FF99A4");
            p.TabActiveBg = Ui.Hex("#1F1F1F");
            p.TabHoverBg = Ui.Hex("#2C2C2C");
            p.TabActiveText = Ui.Hex("#FFFFFF");
            p.TabInactiveText = Ui.Hex("#BFBFBF");
            p.MenuBg = Ui.Hex("#2C2C2C");
            p.MenuBorder = Ui.Hex("#424242");
            p.MenuHover = Ui.Hex("#3D3D3D");
            p.MenuText = Ui.Hex("#FFFFFF");
            p.MenuDisabled = Ui.Hex("#7A7A7A");
            p.FindBg = Ui.Hex("#202020");
            p.InputBg = Ui.Hex("#2D2D2D");
            p.InputBorder = Ui.Hex("#4A4A4A");
            p.InputFg = Ui.Hex("#FFFFFF");
            p.Placeholder = Ui.Hex("#8C8C8C");
            p.CountText = Ui.Hex("#B0B0B0");
            p.StatusBg = Ui.Hex("#202020");
            p.StatusText = Ui.Hex("#D6D6D6");
            p.StatusMuted = Ui.Hex("#A0A0A0");
            p.StatusHover = Ui.Hex("#2E2E2E");
            p.DialogBg = Ui.Hex("#262626");
            p.ButtonBg = Ui.Hex("#2D2D2D");
            p.ButtonHover = Ui.Hex("#3A3A3A");
            p.ToastBg = Ui.Hex("#E8E8E8");
            p.ToastText = Ui.Hex("#1A1A1A");
            p.SelectionInactive = Ui.Hex("#333333");

            p.Caret = Ui.Hex("#FFFFFF");
            p.CaretLineBg = Ui.Hex("#2A2A2A");
            p.LineNumberFg = Ui.Hex("#808080");
            p.LineNumberBg = Ui.Hex("#1F1F1F");
            p.SelectionBg = Ui.Hex("#264F78");
            p.SelectionFg = Ui.Hex("#FFFFFF");
            p.IndentGuide = Ui.Hex("#404040");
            p.WhitespaceFg = Ui.Hex("#5C5C5C");
            p.FoldMarkerFg = Ui.Hex("#A0A0A0");
            p.FoldMarkerBg = Ui.Hex("#1F1F1F");
            p.FoldMarginBg = Ui.Hex("#1F1F1F");
            p.BraceFg = Ui.Hex("#60CDFF");
            p.BraceBadFg = Ui.Hex("#F14C4C");

            p.SetTokens(new string[] {
                /* Default    */ "#D4D4D4",
                /* Comment    */ "#6A9955",
                /* Keyword    */ "#569CD6",
                /* String     */ "#CE9178",
                /* Number     */ "#B5CEA8",
                /* Function   */ "#DCDCAA",
                /* Type       */ "#4EC9B0",
                /* Variable   */ "#9CDCFE",
                /* Constant   */ "#4FC1FF",
                /* Operator   */ "#D4D4D4",
                /* Preproc    */ "#C586C0",
                /* Tag        */ "#569CD6",
                /* Attribute  */ "#9CDCFE",
                /* Error      */ "#F44747",
                /* Heading    */ "#569CD6",
                /* Emphasis   */ "#D7BA7D",
                /* Strong     */ "#DCDCAA",
                /* Link       */ "#3794FF",
                /* Code       */ "#CE9178",
                /* ListMarker */ "#6796E6",
                /* Property   */ "#9CDCFE"
            }, "HBL", "M");
            return p;
        }
    }
}
