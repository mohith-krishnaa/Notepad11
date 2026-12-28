using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Notepad11
{
    public enum TextEncodingKind
    {
        Utf8 = 0,
        Utf8Bom = 1,
        Utf16LE = 2,
        Utf16BE = 3,
        Ansi = 4
    }

    /// <summary>All persisted user settings (settings.ini in %APPDATA%\Notepad11).</summary>
    public sealed class AppSettings
    {
        // ---- file location (portable mode: a "portable" marker file next to the exe switches data beside the exe)
        public static readonly bool PortableMode = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "portable"));
        public static readonly string AppDataDir = PortableMode
            ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".notepad11-data")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Notepad11");
        public static readonly string SettingsPath = Path.Combine(AppDataDir, "settings.ini");
        public static readonly string SessionPath = Path.Combine(AppDataDir, "session.dat");

        // ---- appearance
        public string Theme = "system";           // system | light | dark
        public string FontFamily = "";
        public int FontSize = 11;
        public bool LineNumbers = true;
        public bool WordWrap = false;
        public bool ShowWhitespace = false;
        public bool IndentGuides = true;
        public bool HighlightCurrentLine = true;
        public bool ShowStatusBar = true;

        // ---- editing
        public int TabSize = 4;
        public bool UseSpaces = true;
        public bool AutoIndent = true;
        public bool AutoCloseBrackets = true;
        public int Zoom = 0;

        // ---- behaviour
        public bool RestoreTabs = true;
        public bool AutoSave = false;              // silently write named files 2s after edits (Untitled tabs still rely on session restore)
        public int AutoSaveDelaySec = 2;
        public bool BracketHighlight = true;
        public bool CheckUpdatesOnStartup = true;
        public string LastUpdateCheck = "";        // ISO date of last check (throttles startup checks to once a day)
        public bool SplitView = false;             // secondary pane open
        public bool PreviewPane = false;           // Markdown preview pane open
        public int SplitterX = -1;                 // remembered splitter positions (-1 = default fraction)
        public int PreviewWidth = -1;
        public bool RememberWindow = true;
        public int WindowX = -1, WindowY = -1, WindowW = 1100, WindowH = 720;
        public bool WindowMaximized = false;
        public bool ShowWelcome = true;
        public int DefaultEol = 0;                // 0 CRLF, 1 CR, 2 LF

        // ---- find/replace state
        public bool FindMatchCase = false;
        public bool FindWholeWord = false;
        public bool FindRegex = false;
        public string LastSearch = "";
        public string LastReplace = "";

        public List<string> RecentFiles = new List<string>();

        public void Normalize()
        {
            if (Theme != "light" && Theme != "dark") Theme = "system";
            if (FontSize < 6) FontSize = 6;
            if (FontSize > 72) FontSize = 72;
            if (TabSize < 1) TabSize = 1;
            if (TabSize > 16) TabSize = 16;
            if (Zoom < -10) Zoom = -10;
            if (Zoom > 30) Zoom = 30;
            if (DefaultEol < 0 || DefaultEol > 2) DefaultEol = 0;
            if (AutoSaveDelaySec < 1) AutoSaveDelaySec = 1;
            if (AutoSaveDelaySec > 60) AutoSaveDelaySec = 60;
            if (SplitterX < -1) SplitterX = -1;
            if (PreviewWidth < -1) PreviewWidth = -1;
            if (WindowW < 360) WindowW = 1100;
            if (WindowH < 240) WindowH = 720;
            if (string.IsNullOrEmpty(FontFamily)) FontFamily = Ui.PickMonoFont();
            if (RecentFiles == null) RecentFiles = new List<string>();
        }

        public void AddRecent(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            RecentFiles.RemoveAll(delegate(string p) { return string.Equals(p, path, StringComparison.OrdinalIgnoreCase); });
            RecentFiles.Insert(0, path);
            while (RecentFiles.Count > 12) RecentFiles.RemoveAt(RecentFiles.Count - 1);
        }

        public void RemoveRecent(string path)
        {
            RecentFiles.RemoveAll(delegate(string p) { return string.Equals(p, path, StringComparison.OrdinalIgnoreCase); });
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (File.Exists(SettingsPath))
                {
                    foreach (string raw in File.ReadAllLines(SettingsPath, Encoding.UTF8))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1).Trim();
                        s.Set(key, val);
                    }
                }
            }
            catch { }
            s.Normalize();
            return s;
        }

        private static bool Bool(string v) { return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase); }
        private static int Int(string v, int fallback) { int n; return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : fallback; }

        private void Set(string key, string val)
        {
            switch (key.ToLowerInvariant())
            {
                case "theme": Theme = val.ToLowerInvariant(); break;
                case "fontfamily": FontFamily = val; break;
                case "fontsize": FontSize = Int(val, FontSize); break;
                case "linenumbers": LineNumbers = Bool(val); break;
                case "wordwrap": WordWrap = Bool(val); break;
                case "showwhitespace": ShowWhitespace = Bool(val); break;
                case "indentguides": IndentGuides = Bool(val); break;
                case "highlightcurrentline": HighlightCurrentLine = Bool(val); break;
                case "showstatusbar": ShowStatusBar = Bool(val); break;
                case "tabsize": TabSize = Int(val, TabSize); break;
                case "usespaces": UseSpaces = Bool(val); break;
                case "autoindent": AutoIndent = Bool(val); break;
                case "autoclosebrackets": AutoCloseBrackets = Bool(val); break;
                case "zoom": Zoom = Int(val, Zoom); break;
                case "restoretabs": RestoreTabs = Bool(val); break;
                case "autosave": AutoSave = Bool(val); break;
                case "autosavedelaysec": AutoSaveDelaySec = Int(val, AutoSaveDelaySec); break;
                case "brackethighlight": BracketHighlight = Bool(val); break;
                case "checkupdatesonstartup": CheckUpdatesOnStartup = Bool(val); break;
                case "lastupdatecheck": LastUpdateCheck = val; break;
                case "splitview": SplitView = Bool(val); break;
                case "previewpane": PreviewPane = Bool(val); break;
                case "splitterx": SplitterX = Int(val, SplitterX); break;
                case "previewwidth": PreviewWidth = Int(val, PreviewWidth); break;
                case "rememberwindow": RememberWindow = Bool(val); break;
                case "windowx": WindowX = Int(val, WindowX); break;
                case "windowy": WindowY = Int(val, WindowY); break;
                case "windoww": WindowW = Int(val, WindowW); break;
                case "windowh": WindowH = Int(val, WindowH); break;
                case "windowmaximized": WindowMaximized = Bool(val); break;
                case "showwelcome": ShowWelcome = Bool(val); break;
                case "defaulteol": DefaultEol = Int(val, DefaultEol); break;
                case "findmatchcase": FindMatchCase = Bool(val); break;
                case "findwholeword": FindWholeWord = Bool(val); break;
                case "findregex": FindRegex = Bool(val); break;
                case "lastsearch": LastSearch = Unescape(val); break;
                case "lastreplace": LastReplace = Unescape(val); break;
                case "recent":
                    if (val.Length > 0) RecentFiles.Add(Unescape(val));
                    break;
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppDataDir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Notepad 11 settings");
                sb.AppendLine("Theme=" + Theme);
                sb.AppendLine("FontFamily=" + FontFamily);
                sb.AppendLine("FontSize=" + FontSize);
                sb.AppendLine("LineNumbers=" + (LineNumbers ? "1" : "0"));
                sb.AppendLine("WordWrap=" + (WordWrap ? "1" : "0"));
                sb.AppendLine("ShowWhitespace=" + (ShowWhitespace ? "1" : "0"));
                sb.AppendLine("IndentGuides=" + (IndentGuides ? "1" : "0"));
                sb.AppendLine("HighlightCurrentLine=" + (HighlightCurrentLine ? "1" : "0"));
                sb.AppendLine("ShowStatusBar=" + (ShowStatusBar ? "1" : "0"));
                sb.AppendLine("TabSize=" + TabSize);
                sb.AppendLine("UseSpaces=" + (UseSpaces ? "1" : "0"));
                sb.AppendLine("AutoIndent=" + (AutoIndent ? "1" : "0"));
                sb.AppendLine("AutoCloseBrackets=" + (AutoCloseBrackets ? "1" : "0"));
                sb.AppendLine("Zoom=" + Zoom);
                sb.AppendLine("RestoreTabs=" + (RestoreTabs ? "1" : "0"));
                sb.AppendLine("AutoSave=" + (AutoSave ? "1" : "0"));
                sb.AppendLine("AutoSaveDelaySec=" + AutoSaveDelaySec);
                sb.AppendLine("BracketHighlight=" + (BracketHighlight ? "1" : "0"));
                sb.AppendLine("CheckUpdatesOnStartup=" + (CheckUpdatesOnStartup ? "1" : "0"));
                sb.AppendLine("LastUpdateCheck=" + (LastUpdateCheck ?? ""));
                sb.AppendLine("SplitView=" + (SplitView ? "1" : "0"));
                sb.AppendLine("PreviewPane=" + (PreviewPane ? "1" : "0"));
                sb.AppendLine("SplitterX=" + SplitterX);
                sb.AppendLine("PreviewWidth=" + PreviewWidth);
                sb.AppendLine("RememberWindow=" + (RememberWindow ? "1" : "0"));
                sb.AppendLine("WindowX=" + WindowX);
                sb.AppendLine("WindowY=" + WindowY);
                sb.AppendLine("WindowW=" + WindowW);
                sb.AppendLine("WindowH=" + WindowH);
                sb.AppendLine("WindowMaximized=" + (WindowMaximized ? "1" : "0"));
                sb.AppendLine("ShowWelcome=" + (ShowWelcome ? "1" : "0"));
                sb.AppendLine("DefaultEol=" + DefaultEol);
                sb.AppendLine("FindMatchCase=" + (FindMatchCase ? "1" : "0"));
                sb.AppendLine("FindWholeWord=" + (FindWholeWord ? "1" : "0"));
                sb.AppendLine("FindRegex=" + (FindRegex ? "1" : "0"));
                sb.AppendLine("LastSearch=" + Escape(LastSearch));
                sb.AppendLine("LastReplace=" + Escape(LastReplace));
                foreach (string r in RecentFiles) sb.AppendLine("Recent=" + Escape(r));
                string tmp = SettingsPath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(SettingsPath)) File.Replace(tmp, SettingsPath, null);
                else File.Move(tmp, SettingsPath);
            }
            catch { }
        }

        private static string Escape(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        private static string Unescape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    if (n == 'n') sb.Append('\n');
                    else if (n == 'r') sb.Append('\r');
                    else if (n == 't') sb.Append('\t');
                    else if (n == '\\') sb.Append('\\');
                    else { sb.Append('\\'); sb.Append(n); }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public ThemePalette ResolveTheme()
        {
            if (Theme == "light") return ThemePalette.Light();
            if (Theme == "dark") return ThemePalette.Dark();
            bool dark = false;
            try
            {
                using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("AppsUseLightTheme");
                        if (v is int) dark = ((int)v) == 0;
                    }
                }
            }
            catch { }
            return dark ? ThemePalette.Dark() : ThemePalette.Light();
        }
    }

    /// <summary>One restored/opened buffer stored for session persistence.</summary>
    public sealed class SessionTab
    {
        public string FilePath = "";
        public string Text = "";
        public int Codepage;          // TextEncodingKind
        public int EolMode;           // 0 CRLF, 1 CR, 2 LF
        public int Caret;
        public int Anchor;
        public int FirstVisibleLine;
        public int Zoom;
        public string LanguageId = "";
        public bool LanguageManual;
        public bool Dirty;
        public string SecondaryPath = "";   // file shown in the split pane (v1.2; "" = none)
        public int SecondaryCaret;
    }

    /// <summary>Binary session store: %APPDATA%\Notepad11\session.dat</summary>
    public static class SessionStore
    {
        private const uint Magic = 0x3131504E; // "NP11"
        private const int Version = 2;         // v2 appends SecondaryPath/SecondaryCaret per tab; v1 files still load

        public static List<SessionTab> Load(out int activeIndex)
        {
            activeIndex = 0;
            List<SessionTab> list = new List<SessionTab>();
            try
            {
                if (!File.Exists(AppSettings.SessionPath)) return list;
                using (FileStream fs = new FileStream(AppSettings.SessionPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (BinaryReader br = new BinaryReader(fs, Encoding.UTF8))
                {
                    if (br.ReadUInt32() != Magic) return list;
                    int ver = br.ReadInt32();
                    if (ver != Version) return list;
                    int count = br.ReadInt32();
                    if (count < 0 || count > 200) return list;
                    activeIndex = br.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        SessionTab t = new SessionTab();
                        t.FilePath = br.ReadString();
                        t.Text = br.ReadString();
                        t.Codepage = br.ReadInt32();
                        t.EolMode = br.ReadInt32();
                        t.Caret = br.ReadInt32();
                        t.Anchor = br.ReadInt32();
                        t.FirstVisibleLine = br.ReadInt32();
                        t.Zoom = br.ReadInt32();
                        t.LanguageId = br.ReadString();
                        t.LanguageManual = br.ReadBoolean();
                        t.Dirty = br.ReadBoolean();
                        if (ver >= 2 && fs.Position < fs.Length) t.SecondaryPath = br.ReadString();
                        if (ver >= 2 && fs.Position < fs.Length) t.SecondaryCaret = br.ReadInt32();
                        list.Add(t);
                    }
                }
            }
            catch { list.Clear(); activeIndex = 0; }
            return list;
        }

        public static bool Save(List<SessionTab> tabs, int activeIndex)
        {
            if (tabs == null) return false;
            try
            {
                Directory.CreateDirectory(AppSettings.AppDataDir);
                string tmp = AppSettings.SessionPath + ".tmp";
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (BinaryWriter bw = new BinaryWriter(fs, Encoding.UTF8))
                {
                    bw.Write(Magic);
                    bw.Write(Version);
                    bw.Write(tabs.Count);
                    bw.Write(activeIndex);
                    foreach (SessionTab t in tabs)
                    {
                        bw.Write(t.FilePath ?? "");
                        bw.Write(t.Text ?? "");
                        bw.Write(t.Codepage);
                        bw.Write(t.EolMode);
                        bw.Write(t.Caret);
                        bw.Write(t.Anchor);
                        bw.Write(t.FirstVisibleLine);
                        bw.Write(t.Zoom);
                        bw.Write(t.LanguageId ?? "");
                        bw.Write(t.LanguageManual);
                        bw.Write(t.Dirty);
                        bw.Write(t.SecondaryPath ?? "");
                        bw.Write(t.SecondaryCaret);
                    }
                    bw.Flush();
                    fs.Flush(true);
                }
                if (File.Exists(AppSettings.SessionPath)) File.Replace(tmp, AppSettings.SessionPath, null);
                else File.Move(tmp, AppSettings.SessionPath);
                return true;
            }
            catch { return false; }
        }

        public static void Delete()
        {
            try { if (File.Exists(AppSettings.SessionPath)) File.Delete(AppSettings.SessionPath); } catch { }
        }
    }
}
