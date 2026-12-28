using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Notepad11
{
    /// <summary>Loads Scintilla.dll and Lexilla.dll from the application folder.</summary>
    public static class ScintillaLoader
    {
        public static IntPtr ScintillaModule;
        public static IntPtr LexillaModule;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr CreateLexerDelegate(IntPtr name);

        private static CreateLexerDelegate createLexer;

        public static void Load()
        {
            if (ScintillaModule != IntPtr.Zero) return;
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string lexillaPath = Path.Combine(dir, "Lexilla.dll");
            string scintillaPath = Path.Combine(dir, "Scintilla.dll");
            if (!File.Exists(lexillaPath)) throw new FileNotFoundException("Lexilla.dll was not found next to Notepad11.exe.", lexillaPath);
            if (!File.Exists(scintillaPath)) throw new FileNotFoundException("Scintilla.dll was not found next to Notepad11.exe.", scintillaPath);

            LexillaModule = NativeMethods.LoadLibrary(lexillaPath);
            if (LexillaModule == IntPtr.Zero) throw new InvalidOperationException("Could not load Lexilla.dll (error " + Marshal.GetLastWin32Error() + ").");
            ScintillaModule = NativeMethods.LoadLibrary(scintillaPath);
            if (ScintillaModule == IntPtr.Zero) throw new InvalidOperationException("Could not load Scintilla.dll (error " + Marshal.GetLastWin32Error() + ").");

            IntPtr createPtr = NativeMethods.GetProcAddress(LexillaModule, "CreateLexer");
            if (createPtr == IntPtr.Zero) throw new InvalidOperationException("Lexilla.dll does not export CreateLexer.");
            createLexer = (CreateLexerDelegate)Marshal.GetDelegateForFunctionPointer(createPtr, typeof(CreateLexerDelegate));
        }

        public static IntPtr CreateLexer(string name)
        {
            if (string.IsNullOrEmpty(name)) return IntPtr.Zero;
            IntPtr p = ScintillaControl.AllocUtf8(name);
            try { return createLexer(p); }
            finally { Marshal.FreeHGlobal(p); }
        }
    }

    /// <summary>A thin managed wrapper around one Scintilla child window.</summary>
    public sealed class ScintillaControl : IDisposable
    {
        // ---- messages (numbers verified against Scintilla 5.7.0 Scintilla.iface) ----
        public const uint SCI_ADDTEXT = 2001;
        public const uint SCI_INSERTTEXT = 2003;
        public const uint SCI_CLEARALL = 2004;
        public const uint SCI_GETLENGTH = 2006;
        public const uint SCI_GETCHARAT = 2007;
        public const uint SCI_GETCURRENTPOS = 2008;
        public const uint SCI_GETANCHOR = 2009;
        public const uint SCI_GETSTYLEAT = 2010;
        public const uint SCI_REDO = 2011;
        public const uint SCI_SETUNDOCOLLECTION = 2012;
        public const uint SCI_SELECTALL = 2013;
        public const uint SCI_SETSAVEPOINT = 2014;
        public const uint SCI_CANREDO = 2016;
        public const uint SCI_SETVIEWWS = 2021;
        public const uint SCI_GOTOLINE = 2024;
        public const uint SCI_GETENDSTYLED = 2028;
        public const uint SCI_CONVERTEOLS = 2029;
        public const uint SCI_GETEOLMODE = 2030;
        public const uint SCI_SETEOLMODE = 2031;
        public const uint SCI_SETBUFFEREDDRAW = 2035;
        public const uint SCI_SETTABWIDTH = 2036;
        public const uint SCI_SETCODEPAGE = 2037;
        public const uint SCI_MARKERDEFINE = 2040;
        public const uint SCI_MARKERSETFORE = 2041;
        public const uint SCI_MARKERSETBACK = 2042;
        public const uint SCI_STYLECLEARALL = 2050;
        public const uint SCI_STYLESETFORE = 2051;
        public const uint SCI_STYLESETBACK = 2052;
        public const uint SCI_STYLESETBOLD = 2053;
        public const uint SCI_STYLESETITALIC = 2054;
        public const uint SCI_STYLESETSIZE = 2055;
        public const uint SCI_STYLESETFONT = 2056;
        public const uint SCI_STYLESETEOLFILLED = 2057;
        public const uint SCI_STYLERESETDEFAULT = 2058;
        public const uint SCI_STYLESETUNDERLINE = 2059;
        public const uint SCI_SETSELFOREGROUND = 2067;
        public const uint SCI_SETSELBACK = 2068;
        public const uint SCI_SETCARETFORE = 2069;
        public const uint SCI_SETWORDCHARS = 2077;
        public const uint SCI_BEGINUNDOACTION = 2078;
        public const uint SCI_ENDUNDOACTION = 2079;
        public const uint SCI_INDICSETSTYLE = 2080;
        public const uint SCI_INDICSETFOREGROUND = 2082;
        public const uint SCI_SETWHITESPACEFORE = 2084;
        public const uint SCI_SETWHITESPACEBACK = 2085;
        public const uint SCI_SETWHITESPACESIZE = 2086;
        public const uint SCI_SETCARETLINEVISIBLE = 2096;
        public const uint SCI_SETCARETLINEBACK = 2098;
        public const uint SCI_LINESTATE = 2092;
        public const uint SCI_GETLINESTATE = 2093;
        public const uint SCI_SETINDENT = 2122;
        public const uint SCI_SETUSETABS = 2124;
        public const uint SCI_SETINDENTATIONGUIDES = 2132;
        public const uint SCI_GETLINEENDPOSITION = 2136;
        public const uint SCI_SETREADONLY = 2171;
        public const uint SCI_GETREADONLY = 2140;
        public const uint SCI_SETSELECTIONSTART = 2142;
        public const uint SCI_GETSELECTIONSTART = 2143;
        public const uint SCI_SETSELECTIONEND = 2144;
        public const uint SCI_GETSELECTIONEND = 2145;
        public const uint SCI_BRACEHIGHLIGHT = 2351;
        public const uint SCI_BRACEMATCH = 2353;
        public const uint SCI_GETBRACEPOSITION = 2361;
        public const uint SCI_SETDRAGDROPENABLED = 2646;
        public const uint SCI_GETDRAGDROPENABLED = 2647;
        public const uint SCI_FORMATRANGE = 2007;
        public const uint SCI_GETTEXTRANGEFULL = 2039;
        public const uint SCI_GETFIRSTVISIBLELINE = 2152;
        public const uint SCI_GETLINE = 2153;
        public const uint SCI_GETLINECOUNT = 2154;
        public const uint SCI_SETMARGINLEFT = 2155;
        public const uint SCI_SETMARGINRIGHT = 2157;
        public const uint SCI_GETMODIFY = 2159;
        public const uint SCI_SETSEL = 2160;
        public const uint SCI_LINEFROMPOSITION = 2166;
        public const uint SCI_POSITIONFROMLINE = 2167;
        public const uint SCI_LINESCROLL = 2168;
        public const uint SCI_SCROLLCARET = 2169;
        public const uint SCI_REPLACESEL = 2170;
        public const uint SCI_CANUNDO = 2174;
        public const uint SCI_EMPTYUNDOBUFFER = 2175;
        public const uint SCI_UNDO = 2176;
        public const uint SCI_CUT = 2177;
        public const uint SCI_COPY = 2178;
        public const uint SCI_PASTE = 2179;
        public const uint SCI_GETTEXT = 2182;
        public const uint SCI_SETTEXT = 2181;
        public const uint SCI_SETMODEVENTMASK = 2359;
        public const uint SCI_GETTEXTLENGTH = 2183;
        public const uint SCI_SETCARETWIDTH = 2188;
        public const uint SCI_SETTARGETSTART = 2190;
        public const uint SCI_GETTARGETSTART = 2191;
        public const uint SCI_SETTARGETEND = 2192;
        public const uint SCI_GETTARGETEND = 2193;
        public const uint SCI_REPLACETARGET = 2194;
        public const uint SCI_REPLACETARGETRE = 2195;
        public const uint SCI_SEARCHINTARGET = 2197;
        public const uint SCI_SETSEARCHFLAGS = 2198;
        public const uint SCI_GETSEARCHFLAGS = 2199;
        public const uint SCI_ENSURESVISIBLE = 2232;
        public const uint SCI_SETFIRSTVISIBLELINE = 2613;
        public const uint SCI_GETCOLUMN = 2129;
        public const uint SCI_FINDCOLUMN = 2456;
        public const uint SCI_SCROLLRANGE = 2569;
        public const uint SCI_COUNTCHARACTERS = 2633;
        public const uint SCI_GOTOPOS = 2025;
        public const uint SCI_GETENDSTYLED2 = 2028;

        // margins / folding
        public const uint SCI_SETMARGINTYPEN = 2240;
        public const uint SCI_SETMARGINWIDTHN = 2242;
        public const uint SCI_GETMARGINWIDTHN = 2243;
        public const uint SCI_SETMARGINMASKN = 2244;
        public const uint SCI_SETMARGINSENSITIVEN = 2246;
        public const uint SCI_SETMARGINCURSORN = 2248;
        public const uint SCI_SETMARGINBACKN = 2250;
        public const uint SCI_SETMARGINOPTIONS = 2539;
        public const uint SCI_SETAUTOMATICFOLD = 2663;
        public const uint SCI_SETFOLDMARGINCOLOUR = 2290;
        public const uint SCI_SETFOLDMARGINHICOLOUR = 2291;
        public const uint SCI_SETFOLDFLAGS = 2233;
        public const uint SCI_TOGGLEFOLD = 2231;
        public const uint SCI_FOLDALL = 2662;
        public const uint SCI_SETFOLDLEVEL = 2222;
        public const uint SCI_GETFOLDLEVEL = 2223;
        public const uint SCI_GETFOLDPARENT = 2225;
        public const uint SCI_GETLINEVISIBLE = 2228;

        // wrapping / scrolling / zoom
        public const uint SCI_SETWRAPMODE = 2268;
        public const uint SCI_SETWRAPVISUALFLAGS = 2460;
        public const uint SCI_SETWRAPINDENTMODE = 2472;
        public const uint SCI_SETSCROLLWIDTH = 2274;
        public const uint SCI_SETSCROLLWIDTHTRACKING = 2516;
        public const uint SCI_TEXTWIDTH = 2276;
        public const uint SCI_ZOOMIN = 2333;
        public const uint SCI_ZOOMOUT = 2334;
        public const uint SCI_SETZOOM = 2373;
        public const uint SCI_GETZOOM = 2374;
        public const uint SCI_SETVIEWEOL = 2356;
        public const uint SCI_MARKERSETALPHA = 2476;
        public const uint SCI_MARKERSETBACKSELECTED = 2292;
        public const uint SCI_MARKERENABLEHIGHLIGHT = 2293;

        // command messages
        public const uint SCI_LINEUP = 2302;
        public const uint SCI_LINEDOWN = 2300;
        public const uint SCI_LINECUT = 2337;
        public const uint SCI_LINEDELETE = 2338;
        public const uint SCI_LINETRANSPOSE = 2339;
        public const uint SCI_LOWERCASE = 2340;
        public const uint SCI_UPPERCASE = 2341;
        public const uint SCI_LINEDUPLICATE = 2404;
        public const uint SCI_LINECOPY = 2455;
        public const uint SCI_MOVESELECTEDLINESUP = 2620;
        public const uint SCI_MOVESELECTEDLINESDOWN = 2621;

        // caret, selection, indicators, misc
        public const uint SCI_SETCARETLINEBACKALPHA = 2470;
        public const uint SCI_SETCARETLINEFRAME = 2705;
        public const uint SCI_SETCARETLINELAYER = 2765;
        public const uint SCI_SETSELECTIONLAYER = 2763;
        public const uint SCI_SETSELALPHA = 2478;
        public const uint SCI_SETSEL_EOLFILLED = 2480;
        public const uint SCI_SETMULTIPLESELECTION = 2563;
        public const uint SCI_SETADDITIONALSELECTIONTYPING = 2565;
        public const uint SCI_SETMOUSESELECTIONRECTANGULARSWITCH = 2668;
        public const uint SCI_SETVIRTUALSPACEOPTIONS = 2596;
        public const uint SCI_SETFONTQUALITY = 2611;
        public const uint SCI_SETCOMMANDEVENTS = 2717;
        public const uint SCI_SETIDENTIFIER = 2622;
        public const uint SCI_SETIDLESTYLING = 2692;
        public const uint SCI_SETTECHNOLOGY = 2630;
        public const uint SCI_SETMOUSEDWELLTIME = 2264;
        public const uint SCI_SETTABINDENTS = 2260;
        public const uint SCI_SETBACKSPACEUNINDENTS = 2262;
        public const uint SCI_GETCURRENTLINE = 2023;

        // indicators
        public const uint SCI_INDICSETUNDER = 2510;
        public const uint SCI_INDICSETALPHA = 2523;
        public const uint SCI_INDICSETOUTLINEALPHA = 2558;
        public const uint SCI_SETINDICATORCURRENT = 2500;
        public const uint SCI_GETINDICATORCURRENT = 2501;
        public const uint SCI_SETINDICATORVALUE = 2502;
        public const uint SCI_GETINDICATORVALUE = 2503;
        public const uint SCI_INDICFILLRANGE = 2504;
        public const uint SCI_INDICCLEARRANGE = 2505;
        public const uint SCI_GETTARGETTEXT = 2687;

        // lexer
        public const uint SCI_GETLEXER = 4002;
        public const uint SCI_COLOURISE = 4003;
        public const uint SCI_SETPROPERTY = 4004;
        public const uint SCI_SETKEYWORDS = 4005;
        public const uint SCI_GETPROPERTY = 4008;
        public const uint SCI_GETPROPERTYEXPANDED = 4009;
        public const uint SCI_GETPROPERTYINT = 4010;
        public const uint SCI_GETLEXERLANGUAGE = 4012;
        public const uint SCI_SETILEXER = 4033;

        // ---- values ----
        public const int SC_CP_UTF8 = 65001;
        public const int SC_EOL_CRLF = 0;
        public const int SC_EOL_CR = 1;
        public const int SC_EOL_LF = 2;
        public const int STYLE_DEFAULT = 32;
        public const int STYLE_LINENUMBER = 33;
        public const int STYLE_BRACELIGHT = 34;
        public const int STYLE_BRACEBAD = 35;
        public const int STYLE_CONTROLCHAR = 36;
        public const int STYLE_INDENTGUIDE = 37;
        public const int STYLE_CALLTIP = 38;
        public const int STYLE_FOLDDISPLAYTEXT = 39;

        public const int SC_MARGIN_SYMBOL = 0;
        public const int SC_MARGIN_NUMBER = 1;
        public const int SC_MARK_BOXPLUS = 12;
        public const int SC_MARK_BOXMINUS = 14;
        public const int SC_IV_NONE = 0;
        public const int SC_IV_LOOKBOTH = 3;
        public const int SC_WRAP_NONE = 0;
        public const int SC_WRAP_WORD = 1;
        public const int SC_WRAPINDENT_SAME = 1;
        public const int SC_WS_INVISIBLE = 0;
        public const int SC_WS_VISIBLEALWAYS = 1;
        public const int SC_AUTOMATICFOLD_SHOW = 1;
        public const int SC_AUTOMATICFOLD_CLICK = 2;
        public const int SC_AUTOMATICFOLD_CHANGE = 4;
        public const int SC_LAYER_UNDER_TEXT = 1;
        public const int SC_ALPHA_NOALPHA = 256;
        public const int INDIC_ROUNDBOX = 7;
        public const int SC_MOD_INSERTTEXT = 0x1;
        public const int SC_MOD_DELETETEXT = 0x2;
        public const int SC_MODEVENTMASKALL = 0x7FFFFF;
        public const int SCFIND_NONE = 0;
        public const int SCFIND_WHOLEWORD = 0x2;
        public const int SCFIND_MATCHCASE = 0x4;
        public const int SCFIND_REGEXP = 0x00200000;
        public const int SCFIND_CXX11REGEX = 0x00800000;
        public const int SC_TIME_FOREVER = 10000000;
        public const int SC_EFF_QUALITY_LCD_OPTIMIZED = 3;
        public const int SC_MARK_MASK_25_26 = 0x06000000;
        public const int SC_CURSORARROW = 2;
        public const int SC_FOLDACTION_CONTRACT = 0;
        public const int SC_FOLDACTION_EXPAND = 1;
        public const int SC_FOLDACTION_TOGGLE = 2;
        public const int SC_FOLDACTION_CONTRACT_EVERY_LEVEL = 4;

        // ---- notifications ----
        public const int SCN_STYLENEEDED = 2000;
        public const int SCN_CHARADDED = 2001;
        public const int SCN_SAVEPOINTREACHED = 2002;
        public const int SCN_SAVEPOINTLEFT = 2003;
        public const int SCN_UPDATEUI = 2007;
        public const int SCN_MODIFIED = 2008;
        public const int SCN_MARGINCLICK = 2010;
        public const int SCN_ZOOM = 2018;
        public const int SCN_FOCUSIN = 2028;
        public const int SCN_FOCUSOUT = 2029;

        private IntPtr hwnd;
        private int lastDigits = -1;
        public readonly int IndicatorSearch = 8;

        public IntPtr Handle { get { return hwnd; } }
        public bool IsDisposed { get { return hwnd == IntPtr.Zero; } }

        public ScintillaControl(IntPtr parent)
        {
            ScintillaLoader.Load();
            hwnd = NativeMethods.CreateWindowEx(0, "Scintilla", "", NativeMethods.WS_CHILD | NativeMethods.WS_VISIBLE | NativeMethods.WS_TABSTOP,
                0, 0, 200, 120, parent, IntPtr.Zero, ScintillaLoader.ScintillaModule, IntPtr.Zero);
            if (hwnd == IntPtr.Zero) throw new InvalidOperationException("Could not create the Scintilla editor window (error " + Marshal.GetLastWin32Error() + ").");
            InitDefaults();
        }

        private void InitDefaults()
        {
            Send(SCI_SETCODEPAGE, SC_CP_UTF8);
            Send(SCI_SETBUFFEREDDRAW, 1);
            Send(SCI_SETFONTQUALITY, SC_EFF_QUALITY_LCD_OPTIMIZED);
            Send(SCI_SETMOUSEDWELLTIME, SC_TIME_FOREVER);
            Send(SCI_SETCOMMANDEVENTS, 0);
            Send(SCI_SETMODEVENTMASK, SC_MOD_INSERTTEXT | SC_MOD_DELETETEXT);
            Send(SCI_SETWRAPVISUALFLAGS, 0);
            Send(SCI_SETWRAPINDENTMODE, SC_WRAPINDENT_SAME);
            Send(SCI_SETMULTIPLESELECTION, 1);
            Send(SCI_SETADDITIONALSELECTIONTYPING, 1);
            Send(SCI_SETMOUSESELECTIONRECTANGULARSWITCH, 1);
            Send(SCI_SETVIRTUALSPACEOPTIONS, 0);
            Send(SCI_SETMARGINOPTIONS, 1);
            Send(SCI_SETTABINDENTS, 1);
            Send(SCI_SETBACKSPACEUNINDENTS, 1);
            Send(SCI_SETREADONLY, 0);
            Send(SCI_SETCARETWIDTH, 1);
            Send(SCI_SETAUTOMATICFOLD, SC_AUTOMATICFOLD_SHOW | SC_AUTOMATICFOLD_CHANGE);
            Send(SCI_SETIDLESTYLING, 1);
            Send(SCI_SETINDICATORCURRENT, IndicatorSearch);
            Send(SCI_INDICSETSTYLE, IndicatorSearch, INDIC_ROUNDBOX);
            Send(SCI_INDICSETUNDER, IndicatorSearch, 1);
            Send(SCI_SETSCROLLWIDTHTRACKING, 0);
            Send(SCI_SETWRAPMODE, SC_WRAP_NONE);
        }

        public void Dispose()
        {
            if (hwnd != IntPtr.Zero)
            {
                IntPtr h = hwnd;
                hwnd = IntPtr.Zero;
                try { NativeMethods.DestroyWindow(h); } catch { }
            }
            GC.SuppressFinalize(this);
        }

        // ---------------------------------------------------------------- raw send
        public IntPtr Send(uint msg) { return NativeMethods.SendMessage(hwnd, msg, IntPtr.Zero, IntPtr.Zero); }
        public IntPtr Send(uint msg, int w) { return NativeMethods.SendMessage(hwnd, msg, new IntPtr(w), IntPtr.Zero); }
        public IntPtr Send(uint msg, int w, int l) { return NativeMethods.SendMessage(hwnd, msg, new IntPtr(w), new IntPtr(l)); }
        public IntPtr Send(uint msg, int w, IntPtr l) { return NativeMethods.SendMessage(hwnd, msg, new IntPtr(w), l); }
        public IntPtr Send(uint msg, IntPtr w, IntPtr l) { return NativeMethods.SendMessage(hwnd, msg, w, l); }
        public int SendInt(uint msg) { return (int)NativeMethods.SendMessage(hwnd, msg, IntPtr.Zero, IntPtr.Zero); }
        public int SendInt(uint msg, int w) { return (int)NativeMethods.SendMessage(hwnd, msg, new IntPtr(w), IntPtr.Zero); }
        public int SendInt(uint msg, int w, int l) { return (int)NativeMethods.SendMessage(hwnd, msg, new IntPtr(w), new IntPtr(l)); }

        public static IntPtr AllocUtf8(string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            IntPtr p = Marshal.AllocHGlobal(b.Length + 1);
            if (b.Length > 0) Marshal.Copy(b, 0, p, b.Length);
            Marshal.WriteByte(p, b.Length, 0);
            return p;
        }

        private IntPtr SendString(uint msg, int w, string s)
        {
            IntPtr p = AllocUtf8(s);
            try { return NativeMethods.SendMessage(hwnd, msg, new IntPtr(w), p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        // ---------------------------------------------------------------- text
        public string GetText()
        {
            if (hwnd == IntPtr.Zero) return "";
            int len = SendInt(SCI_GETLENGTH);
            if (len <= 0) return "";
            IntPtr buf = Marshal.AllocHGlobal(len + 1);
            try
            {
                Send(SCI_GETTEXT, len + 1, buf);
                byte[] bytes = new byte[len];
                Marshal.Copy(buf, bytes, 0, len);
                return Encoding.UTF8.GetString(bytes);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        /// <summary>Text with all line endings normalized to \n.</summary>
        public string GetTextLf()
        {
            string t = GetText();
            if (t.IndexOf('\r') < 0) return t;
            return t.Replace("\r\n", "\n").Replace("\r", "\n");
        }

        public void SetText(string text)
        {
            IntPtr p = AllocUtf8(text ?? "");
            try { Send(SCI_SETTEXT, 0, p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        public string GetLine(int line)
        {
            if (line < 0) return "";
            int start = (int)Send(SCI_POSITIONFROMLINE, line);
            int end = (int)Send(SCI_GETLINEENDPOSITION, line);
            int len = end - start;
            if (len <= 0) return "";
            IntPtr buf = Marshal.AllocHGlobal(len + 1);
            try
            {
                Send(SCI_GETLINE, line, buf);
                byte[] bytes = new byte[len];
                Marshal.Copy(buf, bytes, 0, len);
                return Encoding.UTF8.GetString(bytes);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        public void InsertText(int pos, string text)
        {
            IntPtr p = AllocUtf8(text);
            try { Send(SCI_INSERTTEXT, pos, p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        public void ReplaceSel(string text)
        {
            IntPtr p = AllocUtf8(text);
            try { Send(SCI_REPLACESEL, 0, p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        public void DeleteRange(int pos, int length)
        {
            if (length > 0) Send(2645 /* SCI_DELETERANGE */, pos, length);
        }

        // ---------------------------------------------------------------- positions & selection
        public int Length { get { return SendInt(SCI_GETLENGTH); } }
        public int LineCount { get { return Math.Max(1, SendInt(SCI_GETLINECOUNT)); } }
        public int CurrentPos { get { return SendInt(SCI_GETCURRENTPOS); } }
        public int Anchor { get { return SendInt(SCI_GETANCHOR); } }
        public int SelectionStart { get { return SendInt(SCI_GETSELECTIONSTART); } }
        public int SelectionEnd { get { return SendInt(SCI_GETSELECTIONEND); } }
        public bool HasSelection { get { return SelectionStart != SelectionEnd; } }
        public int CountCharacters(int start, int end) { return SendInt(SCI_COUNTCHARACTERS, start, end); }
        public void GotoPos(int pos) { Send(SCI_GOTOPOS, pos); }

        /// <summary>Returns UTF-8 text of a byte range [start, start+length).</summary>
        public string GetTextRange(int start, int length)
        {
            if (length <= 0 || hwnd == IntPtr.Zero) return "";
            SetTarget(start, start + length);
            IntPtr buf = Marshal.AllocHGlobal(length + 1);
            try
            {
                Send(SCI_GETTARGETTEXT, 0, buf);
                byte[] bytes = new byte[length];
                Marshal.Copy(buf, bytes, 0, length);
                return Encoding.UTF8.GetString(bytes);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        public string GetSelectedText()
        {
            int s = SelectionStart, e = SelectionEnd;
            if (e <= s) return "";
            return GetTextRange(s, e - s);
        }
        public int LineFromPosition(int pos) { return SendInt(SCI_LINEFROMPOSITION, pos); }
        public int PositionFromLine(int line) { return SendInt(SCI_POSITIONFROMLINE, line); }
        public int GetLineEndPosition(int line) { return SendInt(SCI_GETLINEENDPOSITION, line); }
        public int GetColumn(int pos) { return SendInt(SCI_GETCOLUMN, pos); }
        public int GetStyleAt(int pos) { return SendInt(SCI_GETSTYLEAT, pos); }
        public int GetCharAt(int pos) { return SendInt(SCI_GETCHARAT, pos); }
        public int FirstVisibleLine { get { return SendInt(SCI_GETFIRSTVISIBLELINE); } set { Send(SCI_SETFIRSTVISIBLELINE, Math.Max(0, value)); } }

        public void SetSel(int anchor, int caret) { Send(SCI_SETSEL, anchor, caret); }
        public void SelectAll() { Send(SCI_SELECTALL); }
        public void SetSelectionEmpty(int pos) { SetSel(pos, pos); }
        public void EnsureVisible(int line) { Send(SCI_ENSURESVISIBLE, Math.Max(0, line)); }
        public void GotoLine(int line)
        {
            line = Math.Max(0, Math.Min(LineCount - 1, line));
            int pos = PositionFromLine(line);
            SetSel(pos, pos);
            EnsureVisible(line);
            ScrollCaret();
        }
        public void ScrollCaret() { Send(SCI_SCROLLCARET); }
        public void ScrollRange(int primary, int secondary) { Send(SCI_SCROLLRANGE, primary, secondary); }

        public bool GetModify() { return SendInt(SCI_GETMODIFY) != 0; }
        public void SetSavePoint() { Send(SCI_SETSAVEPOINT); }
        public bool CanUndo() { return SendInt(SCI_CANUNDO) != 0; }
        public bool CanRedo() { return SendInt(SCI_CANREDO) != 0; }
        public void Undo() { Send(SCI_UNDO); }
        public void Redo() { Send(SCI_REDO); }
        public void EmptyUndoBuffer() { Send(SCI_EMPTYUNDOBUFFER); }
        public void BeginUndoAction() { Send(SCI_BEGINUNDOACTION); }
        public void EndUndoAction() { Send(SCI_ENDUNDOACTION); }
        public void Copy() { Send(SCI_COPY); }
        public void Cut() { Send(SCI_CUT); }
        public void Paste() { Send(SCI_PASTE); }

        // ---------------------------------------------------------------- brace matching (v1.2)
        public void BraceHighlight(int posA, int posB) { Send(SCI_BRACEHIGHLIGHT, posA, posB); }
        public int BraceMatch(int pos) { return SendInt(SCI_BRACEMATCH, pos); }
        public int BraceBadPos(int start, int end) { return SendInt(SCI_GETBRACEPOSITION, start, end); }

        public bool DragDropEnabled { get { return SendInt(SCI_GETDRAGDROPENABLED) != 0; } set { Send(SCI_SETDRAGDROPENABLED, value ? 1 : 0); } }

        // ---------------------------------------------------------------- modes
        public int GetZoom() { return SendInt(SCI_GETZOOM); }
        public void SetZoom(int zoom) { Send(SCI_SETZOOM, zoom); }
        public void ZoomIn() { Send(SCI_ZOOMIN); }
        public void ZoomOut() { Send(SCI_ZOOMOUT); }
        public int GetEolMode() { return SendInt(SCI_GETEOLMODE); }
        public void SetEolMode(int mode) { Send(SCI_SETEOLMODE, mode); }
        public void ConvertEols(int mode) { Send(SCI_CONVERTEOLS, mode); }

        public void SetWrap(bool wrap)
        {
            if (wrap)
            {
                Send(SCI_SETSCROLLWIDTHTRACKING, 0);
                Send(SCI_SETWRAPMODE, SC_WRAP_WORD);
                Send(SCI_SETWRAPVISUALFLAGS, 0);
                Send(SCI_SETWRAPINDENTMODE, SC_WRAPINDENT_SAME);
            }
            else
            {
                Send(SCI_SETWRAPMODE, SC_WRAP_NONE);
                Send(SCI_SETWRAPVISUALFLAGS, 0);
                Send(SCI_SETSCROLLWIDTHTRACKING, 1);
                Send(SCI_SETSCROLLWIDTH, 1);
            }
        }

        public void SetWhitespaceVisible(bool show) { Send(SCI_SETVIEWWS, show ? SC_WS_VISIBLEALWAYS : SC_WS_INVISIBLE); }
        public void SetIndentGuides(bool show) { Send(SCI_SETINDENTATIONGUIDES, show ? SC_IV_LOOKBOTH : SC_IV_NONE); }

        public void SetTabSettings(int tabSize, bool useSpaces)
        {
            Send(SCI_SETTABWIDTH, tabSize);
            Send(SCI_SETINDENT, tabSize);
            Send(SCI_SETUSETABS, useSpaces ? 0 : 1);
        }

        // ---------------------------------------------------------------- searching
        public int SearchInTarget(string text, int start, int end, int flags)
        {
            Send(SCI_SETSEARCHFLAGS, flags);
            Send(SCI_SETTARGETSTART, start);
            Send(SCI_SETTARGETEND, end);
            byte[] b = Encoding.UTF8.GetBytes(text ?? "");
            IntPtr p = Marshal.AllocHGlobal(b.Length + 1);
            try
            {
                if (b.Length > 0) Marshal.Copy(b, 0, p, b.Length);
                Marshal.WriteByte(p, b.Length, 0);
                return (int)Send(SCI_SEARCHINTARGET, b.Length, p);
            }
            finally { Marshal.FreeHGlobal(p); }
        }

        public void SetTarget(int start, int end)
        {
            Send(SCI_SETTARGETSTART, start);
            Send(SCI_SETTARGETEND, end);
        }

        public int GetTargetStart() { return SendInt(SCI_GETTARGETSTART); }
        public int GetTargetEnd() { return SendInt(SCI_GETTARGETEND); }

        public int ReplaceTarget(int length, string text, bool regex)
        {
            IntPtr p = AllocUtf8(text ?? "");
            try { return (int)Send(regex ? SCI_REPLACETARGETRE : SCI_REPLACETARGET, length, p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        // ---------------------------------------------------------------- indicators
        public void ClearSearchIndicator()
        {
            Send(SCI_SETINDICATORCURRENT, IndicatorSearch);
            int len = Length;
            if (len > 0) Send(SCI_INDICCLEARRANGE, 0, len);
        }

        public void MarkSearchMatch(int start, int length)
        {
            Send(SCI_SETINDICATORCURRENT, IndicatorSearch);
            if (length > 0) Send(SCI_INDICFILLRANGE, start, length);
        }

        // ---------------------------------------------------------------- folding
        public void ToggleFold(int line) { Send(SCI_TOGGLEFOLD, line); }
        public void FoldAll(int action) { Send(SCI_FOLDALL, action); }

        public int TextWidth(int style, string text) { return (int)SendString(SCI_TEXTWIDTH, style, text); }

        // ---------------------------------------------------------------- lexer & styles
        public void SetLexer(LanguageDef lang)
        {
            IntPtr lexer = IntPtr.Zero;
            if (lang != null && !string.IsNullOrEmpty(lang.LexerName)) lexer = ScintillaLoader.CreateLexer(lang.LexerName);
            Send(SCI_SETILEXER, IntPtr.Zero, lexer);
            if (lexer != IntPtr.Zero && lang != null)
            {
                if (lang.KeywordSets != null)
                {
                    for (int i = 0; i < lang.KeywordSets.Length; i++)
                    {
                        string kw = lang.KeywordSets[i];
                        if (!string.IsNullOrEmpty(kw)) SendString(SCI_SETKEYWORDS, i, kw);
                    }
                }
                if (lang.Properties != null)
                {
                    foreach (string prop in lang.Properties)
                    {
                        int eq = prop.IndexOf('=');
                        if (eq <= 0) continue;
                        SetProperty(prop.Substring(0, eq), prop.Substring(eq + 1));
                    }
                }
            }
        }

        public void SetProperty(string key, string value)
        {
            IntPtr k = AllocUtf8(key);
            IntPtr v = AllocUtf8(value);
            try { Send(SCI_SETPROPERTY, k, v); }
            finally { Marshal.FreeHGlobal(k); Marshal.FreeHGlobal(v); }
        }

        public string GetLexerLanguage()
        {
            IntPtr buf = Marshal.AllocHGlobal(128);
            try
            {
                Send(SCI_GETLEXERLANGUAGE, 128, buf);
                return Marshal.PtrToStringAnsi(buf);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        private void StyleSetFont(int style, string font) { SendString(SCI_STYLESETFONT, style, font); }
        private void StyleSetSize(int style, int size) { Send(SCI_STYLESETSIZE, style, size); }
        private void StyleSetBold(int style, bool on) { Send(SCI_STYLESETBOLD, style, on ? 1 : 0); }
        private void StyleSetItalic(int style, bool on) { Send(SCI_STYLESETITALIC, style, on ? 1 : 0); }
        private void StyleSetUnderline(int style, bool on) { Send(SCI_STYLESETUNDERLINE, style, on ? 1 : 0); }
        private void StyleSetFore(int style, Color c) { Send(SCI_STYLESETFORE, style, Ui.ColorRef(c)); }
        private void StyleSetBack(int style, Color c) { Send(SCI_STYLESETBACK, style, Ui.ColorRef(c)); }

        /// <summary>Applies colours, font, margins, wrapping, whitespace and lexer styles for the current document.</summary>
        public void ApplyAppearance(ThemePalette p, AppSettings s, LanguageDef lang, int zoom)
        {
            // editor colours
            Send(SCI_SETCARETFORE, Ui.ColorRef(p.Caret));
            Send(SCI_SETCARETLINEVISIBLE, s.HighlightCurrentLine ? 1 : 0);
            Send(SCI_SETCARETLINEBACK, Ui.ColorRef(p.CaretLineBg));
            Send(SCI_SETCARETLINEBACKALPHA, 255);
            Send(SCI_SETCARETLINEFRAME, 0);
            Send(SCI_SETCARETLINELAYER, SC_LAYER_UNDER_TEXT);
            Send(SCI_SETSELFOREGROUND, 1, Ui.ColorRef(p.SelectionFg));
            Send(SCI_SETSELBACK, 1, Ui.ColorRef(p.SelectionBg));
            Send(SCI_SETSELALPHA, SC_ALPHA_NOALPHA);
            Send(SCI_SETSEL_EOLFILLED, 1);
            Send(SCI_SETWHITESPACEFORE, 1, Ui.ColorRef(p.WhitespaceFg));
            Send(SCI_SETWHITESPACEBACK, 1, Ui.ColorRef(p.EditorBg));
            Send(SCI_SETWHITESPACESIZE, 1);
            Send(SCI_INDICSETFOREGROUND, IndicatorSearch, Ui.ColorRef(p.Accent));
            Send(SCI_INDICSETALPHA, IndicatorSearch, 70);
            Send(SCI_INDICSETOUTLINEALPHA, IndicatorSearch, 150);
            Send(SCI_SETINDICATORCURRENT, IndicatorSearch);

            // wrapping, whitespace, indentation
            SetWrap(s.WordWrap);
            SetWhitespaceVisible(s.ShowWhitespace);
            SetIndentGuides(s.IndentGuides);
            SetTabSettings(s.TabSize, s.UseSpaces);

            // default style then every syntax style
            Send(SCI_STYLERESETDEFAULT);
            string font = s.FontFamily;
            int fontSize = Math.Max(6, Math.Min(72, s.FontSize));
            ConfigurePredefinedStyle(STYLE_DEFAULT, font, fontSize, p.EditorFg, p.EditorBg, false, false);
            Send(SCI_STYLECLEARALL);

            bool hasLexer = lang != null && !string.IsNullOrEmpty(lang.LexerName);
            if (hasLexer)
            {
                for (int st = 0; st <= 127; st++)
                {
                    TokenKind kind = lang.StyleKind(st);
                    ConfigurePredefinedStyle(st, font, fontSize, p.Token(kind), p.EditorBg, p.IsBold(kind), p.IsItalic(kind));
                    StyleSetUnderline(st, kind == TokenKind.Link);
                }
            }

            // predefined styles
            ConfigurePredefinedStyle(STYLE_LINENUMBER, font, fontSize, p.LineNumberFg, p.LineNumberBg, false, false);
            ConfigurePredefinedStyle(STYLE_BRACELIGHT, font, fontSize, p.BraceFg, p.EditorBg, true, false);
            ConfigurePredefinedStyle(STYLE_BRACEBAD, font, fontSize, p.BraceBadFg, p.EditorBg, true, false);
            ConfigurePredefinedStyle(STYLE_CONTROLCHAR, font, fontSize, p.TextMuted, p.EditorBg, false, false);
            ConfigurePredefinedStyle(STYLE_INDENTGUIDE, font, fontSize, p.IndentGuide, p.EditorBg, false, false);
            ConfigurePredefinedStyle(STYLE_CALLTIP, font, fontSize, p.Text, p.MenuBg, false, false);
            ConfigurePredefinedStyle(STYLE_FOLDDISPLAYTEXT, font, fontSize, p.TextMuted, p.EditorBg, false, false);

            // margins and folding
            Send(SCI_SETMARGINTYPEN, 0, SC_MARGIN_NUMBER);
            Send(SCI_SETMARGINBACKN, 0, Ui.ColorRef(p.LineNumberBg));
            Send(SCI_SETMARGINLEFT, 0, Ui.S(4));
            Send(SCI_SETMARGINRIGHT, 0, 0);
            lastDigits = -1;
            UpdateLineNumberMargin(s.LineNumbers);

            bool canFold = hasLexer && lang.CanFold;
            Send(SCI_SETMARGINTYPEN, 1, SC_MARGIN_SYMBOL);
            Send(SCI_SETMARGINMASKN, 1, SC_MARK_MASK_25_26);
            Send(SCI_SETMARGINSENSITIVEN, 1, 1);
            Send(SCI_SETMARGINCURSORN, 1, SC_CURSORARROW);
            Send(SCI_SETMARGINBACKN, 1, Ui.ColorRef(p.FoldMarginBg));
            Send(SCI_SETMARGINWIDTHN, 1, canFold ? Ui.S(16) : 0);
            Send(SCI_SETFOLDMARGINCOLOUR, 1, Ui.ColorRef(p.FoldMarginBg));
            Send(SCI_SETFOLDMARGINHICOLOUR, 1, Ui.ColorRef(p.FoldMarginBg));
            Send(SCI_MARKERDEFINE, 25, SC_MARK_BOXMINUS);
            Send(SCI_MARKERSETFORE, 25, Ui.ColorRef(p.FoldMarkerFg));
            Send(SCI_MARKERSETBACK, 25, Ui.ColorRef(p.FoldMarkerBg));
            Send(SCI_MARKERDEFINE, 26, SC_MARK_BOXPLUS);
            Send(SCI_MARKERSETFORE, 26, Ui.ColorRef(p.FoldMarkerFg));
            Send(SCI_MARKERSETBACK, 26, Ui.ColorRef(p.FoldMarkerBg));

            // zoom & refresh styling
            Send(SCI_SETZOOM, zoom);
            Send(SCI_COLOURISE, 0, -1);
        }

        private void ConfigurePredefinedStyle(int style, string font, int size, Color fore, Color back, bool bold, bool italic)
        {
            StyleSetFont(style, font);
            StyleSetSize(style, size);
            StyleSetFore(style, fore);
            StyleSetBack(style, back);
            StyleSetBold(style, bold);
            StyleSetItalic(style, italic);
            StyleSetUnderline(style, false);
        }

        public void UpdateLineNumberMargin(bool show)
        {
            if (hwnd == IntPtr.Zero) return;
            if (!show) { Send(SCI_SETMARGINWIDTHN, 0, 0); lastDigits = -1; return; }
            int lines = LineCount;
            int digits = lines.ToString().Length;
            int w = TextWidth(STYLE_LINENUMBER, new string('9', Math.Max(2, digits))) + Ui.S(18);
            Send(SCI_SETMARGINWIDTHN, 0, Math.Max(Ui.S(34), w));
            lastDigits = digits;
        }

        public void RefreshLineNumberWidthIfNeeded(bool lineNumbersVisible)
        {
            if (!lineNumbersVisible) return;
            int digits = LineCount.ToString().Length;
            if (digits != lastDigits) UpdateLineNumberMargin(true);
        }
    }
}
