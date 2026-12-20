using System;
using System.IO;
using System.Text;

namespace Notepad11
{
    public sealed class LoadedFile
    {
        public string Text = "";
        public TextEncodingKind Encoding = TextEncodingKind.Utf8;
        public int EolMode = ScintillaControl.SC_EOL_CRLF;
        public bool IsBinary = false;
        public long ByteLength = 0;
        public bool HadMixedEols = false;
    }

    /// <summary>File reading/writing with BOM + UTF-8 detection, line-ending detection, and safe (temp + replace) writes.</summary>
    public static class FileCodec
    {
        public const int MaxFileBytes = 64 * 1024 * 1024; // 64 MB safety limit

        public static string EncodingName(TextEncodingKind k)
        {
            switch (k)
            {
                case TextEncodingKind.Utf8Bom: return "UTF-8 BOM";
                case TextEncodingKind.Utf16LE: return "UTF-16 LE";
                case TextEncodingKind.Utf16BE: return "UTF-16 BE";
                case TextEncodingKind.Ansi: return "ANSI";
                default: return "UTF-8";
            }
        }

        public static Encoding GetEncoding(TextEncodingKind k)
        {
            switch (k)
            {
                case TextEncodingKind.Utf8Bom: return new UTF8Encoding(true);
                case TextEncodingKind.Utf16LE: return new UnicodeEncoding(false, true);
                case TextEncodingKind.Utf16BE: return new UnicodeEncoding(true, true);
                case TextEncodingKind.Ansi: return Encoding.Default;
                default: return new UTF8Encoding(false);
            }
        }

        public static string EolText(int mode)
        {
            if (mode == ScintillaControl.SC_EOL_LF) return "\n";
            if (mode == ScintillaControl.SC_EOL_CR) return "\r";
            return "\r\n";
        }

        public static string EolName(int mode)
        {
            if (mode == ScintillaControl.SC_EOL_LF) return "LF";
            if (mode == ScintillaControl.SC_EOL_CR) return "CR";
            return "CRLF";
        }

        /// <summary>Normalizes any mix of CRLF / LF / CR into the requested EOL mode.</summary>
        public static string NormalizeEol(string text, int mode)
        {
            if (text == null) return "";
            string lf = text.Replace("\r\n", "\n").Replace('\r', '\n');
            if (mode == ScintillaControl.SC_EOL_LF) return lf;
            if (mode == ScintillaControl.SC_EOL_CR) return lf.Replace('\n', '\r');
            return lf.Replace("\n", "\r\n");
        }

        public static LoadedFile ReadFile(string path)
        {
            return ReadBytes(File.ReadAllBytes(path));
        }

        public static LoadedFile ReadBytes(byte[] bytes)
        {
            LoadedFile f = new LoadedFile();
            f.ByteLength = bytes.Length;
            if (bytes.Length == 0)
            {
                f.Encoding = TextEncodingKind.Utf8;
                f.EolMode = ScintillaControl.SC_EOL_CRLF;
                return f;
            }

            string text = null;
            TextEncodingKind enc = TextEncodingKind.Utf8;
            bool binary = false;

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                enc = TextEncodingKind.Utf8Bom;
                text = new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
            }
            else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                enc = TextEncodingKind.Utf16LE;
                text = new UnicodeEncoding(false, false).GetString(bytes, 2, bytes.Length - 2);
            }
            else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                enc = TextEncodingKind.Utf16BE;
                text = new UnicodeEncoding(true, false).GetString(bytes, 2, bytes.Length - 2);
            }
            else
            {
                // binary sniff: NUL byte or many control characters in the first 8 KB
                int sample = Math.Min(bytes.Length, 8192);
                int ctrl = 0;
                for (int i = 0; i < sample; i++)
                {
                    byte b = bytes[i];
                    if (b == 0) { binary = true; break; }
                    if (b < 0x20 && b != 9 && b != 10 && b != 13 && b != 12 && b != 8 && b != 27 && b != 7) ctrl++;
                }
                if (!binary && ctrl > sample / 10) binary = true;

                if (binary)
                {
                    f.IsBinary = true;
                    f.Encoding = TextEncodingKind.Ansi;
                    text = Encoding.Default.GetString(bytes);
                }
                else
                {
                    try
                    {
                        UTF8Encoding strict = new UTF8Encoding(false, true);
                        text = strict.GetString(bytes);
                        enc = TextEncodingKind.Utf8;
                    }
                    catch
                    {
                        text = Encoding.Default.GetString(bytes);
                        enc = TextEncodingKind.Ansi;
                    }
                }
            }

            // strip stray NULs and lone UTF-16 surrogates that could confuse the editor
            if (!f.IsBinary && text.IndexOf('\0') >= 0) text = text.Replace("\0", "");
            text = SanitizeSurrogates(text);

            f.Text = text;
            f.Encoding = enc;
            f.EolMode = DetectEol(text, out f.HadMixedEols);
            return f;
        }

        private static int DetectEol(string text, out bool mixed)
        {
            mixed = false;
            int crlf = 0, lf = 0, cr = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n') { crlf++; i++; }
                    else cr++;
                }
                else if (c == '\n') lf++;
            }
            int kinds = (crlf > 0 ? 1 : 0) + (lf > 0 ? 1 : 0) + (cr > 0 ? 1 : 0);
            mixed = kinds > 1;
            if (crlf >= lf && crlf >= cr) return ScintillaControl.SC_EOL_CRLF;
            if (lf >= cr) return ScintillaControl.SC_EOL_LF;
            return ScintillaControl.SC_EOL_CR;
        }

        private static string SanitizeSurrogates(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = null;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
                    {
                        if (sb != null) { sb.Append(c); sb.Append(s[i + 1]); }
                        i++;
                    }
                    else
                    {
                        if (sb == null) { sb = new StringBuilder(s.Length); sb.Append(s, 0, i); }
                        sb.Append('\uFFFD');
                    }
                }
                else if (char.IsLowSurrogate(c))
                {
                    if (sb == null) { sb = new StringBuilder(s.Length); sb.Append(s, 0, i); }
                    sb.Append('\uFFFD');
                }
                else if (sb != null) sb.Append(c);
            }
            return sb == null ? s : sb.ToString();
        }

        /// <summary>True when some characters cannot be represented in the target encoding and would become '?'.</summary>
        public static bool IsLossy(string text, TextEncodingKind kind)
        {
            if (kind != TextEncodingKind.Ansi) return false;
            Encoding e = Encoding.Default;
            string round = e.GetString(e.GetBytes(text));
            return !string.Equals(round, text, StringComparison.Ordinal);
        }

        public static byte[] Encode(string text, TextEncodingKind kind)
        {
            Encoding e = GetEncoding(kind);
            byte[] preamble = e.GetPreamble();
            byte[] body = e.GetBytes(text ?? "");
            if (preamble == null || preamble.Length == 0) return body;
            byte[] result = new byte[preamble.Length + body.Length];
            Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
            Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
            return result;
        }

        /// <summary>
        /// Writes bytes to the destination using a temp file in the same folder + atomic replace where possible,
        /// with a direct-write fallback for folders that don't allow extra files.
        /// </summary>
        public static void WriteFileAtomic(string path, byte[] bytes)
        {
            string full = Path.GetFullPath(path);
            string dir = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) throw new DirectoryNotFoundException("The folder does not exist: " + dir);

            string tmp = full + ".np11tmp";
            bool tmpWritten = false;
            try
            {
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }
                tmpWritten = true;
                if (File.Exists(full))
                {
                    try { File.Replace(tmp, full, null); }
                    catch
                    {
                        // e.g. FAT/network shares where Replace is unsupported: fall back to copy-over
                        File.Copy(tmp, full, true);
                        try { File.Delete(tmp); } catch { }
                    }
                }
                else
                {
                    File.Move(tmp, full);
                }
                // clear read-only attribute so the next save succeeds
                FileAttributes attrs = File.GetAttributes(full);
                if ((attrs & FileAttributes.ReadOnly) != 0) File.SetAttributes(full, attrs & ~FileAttributes.ReadOnly);
            }
            catch
            {
                if (tmpWritten) { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
                // last resort: direct overwrite (covers odd file systems / locked temp names)
                using (FileStream fs = new FileStream(full, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }
            }
        }
    }
}
