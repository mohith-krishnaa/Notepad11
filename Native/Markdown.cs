using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Notepad11
{
    /// <summary>Tiny dependency-free Markdown-to-HTML renderer (CommonMark subset) for the preview pane.</summary>
    public static class Markdown
    {
        private static readonly Regex Heading = new Regex(@"^(#{1,6})\s+(.*?)\s*#*\s*$");
        private static readonly Regex Hr = new Regex(@"^\s*([-*_])(\s*\1\s*){2,}$");
        private static readonly Regex Quote = new Regex(@"^>\s?(.*)$");
        private static readonly Regex UList = new Regex(@"^(\s*)([-*+])\s+(.*)$");
        private static readonly Regex OList = new Regex(@"^(\s*)(\d+)[.)]\s+(.*)$");
        private static readonly Regex CodeSpan = new Regex(@"`([^`]+)`");
        private static readonly Regex Image = new Regex(@"!\[([^\]]*)\]\(([^)]+)\)");
        private static readonly Regex Link = new Regex(@"\[([^\]]+)\]\(([^)]+)\)");
        private static readonly Regex Strong1 = new Regex(@"\*\*([^*]+)\*\*");
        private static readonly Regex Strong2 = new Regex(@"__([^_]+)__");
        private static readonly Regex Em1 = new Regex(@"\*([^*]+)\*");
        private static readonly Regex Em2 = new Regex(@"_([^_]+)_");
        private static readonly Regex Strike = new Regex(@"~~([^~]+)~~");
        private static readonly Regex Autolink = new Regex(@"(https?://[^\s<\)]+)");

        /// <summary>Renders Markdown text to a full HTML document.</summary>
        public static string ToHtml(string markdown)
        {
            if (markdown == null) markdown = "";
            string norm = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
            string[] lines = norm.Split('\n');

            StringBuilder body = new StringBuilder();
            List<string> para = new List<string>();
            bool inCode = false;
            StringBuilder code = new StringBuilder();
            bool inList = false;
            bool listOrdered = false;
            int listIndent = -1;

            Action flushPara = delegate
            {
                if (para.Count > 0)
                {
                    body.Append("<p>").Append(Inline(string.Join("\n", para.ToArray()))).Append("</p>\n");
                    para.Clear();
                }
            };
            Action closeList = delegate
            {
                if (inList)
                {
                    body.Append(listOrdered ? "</ol>\n" : "</ul>\n");
                    inList = false;
                    listOrdered = false;
                    listIndent = -1;
                }
            };

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string trimmed = line.Trim();

                if (inCode)
                {
                    if (trimmed.StartsWith("```"))
                    {
                        body.Append("<pre><code>").Append(Escape(code.ToString())).Append("</code></pre>\n");
                        code.Length = 0;
                        inCode = false;
                    }
                    else
                    {
                        if (code.Length > 0) code.Append("\n");
                        code.Append(line);
                    }
                    continue;
                }

                if (trimmed.StartsWith("```"))
                {
                    flushPara(); closeList();
                    inCode = true;
                    code.Length = 0;
                    continue;
                }

                if (trimmed.Length == 0)
                {
                    flushPara(); closeList();
                    continue;
                }

                Match h = Heading.Match(trimmed);
                if (h.Success)
                {
                    flushPara(); closeList();
                    int level = h.Groups[1].Length;
                    body.Append("<h").Append(level).Append(">").Append(Inline(h.Groups[2].Value))
                        .Append("</h").Append(level).Append(">\n");
                    continue;
                }

                if (Hr.IsMatch(trimmed))
                {
                    flushPara(); closeList();
                    body.Append("<hr/>\n");
                    continue;
                }

                Match q = Quote.Match(trimmed);
                if (q.Success)
                {
                    flushPara(); closeList();
                    body.Append("<blockquote>").Append(Inline(q.Groups[1].Value)).Append("</blockquote>\n");
                    continue;
                }

                Match ul = UList.Match(line);
                if (ul.Success)
                {
                    flushPara();
                    int indent = ul.Groups[1].Value.Length;
                    if (!inList || listOrdered || indent != listIndent)
                    {
                        closeList();
                        body.Append("<ul>\n");
                        inList = true; listOrdered = false; listIndent = indent;
                    }
                    body.Append("<li>").Append(Inline(ul.Groups[3].Value)).Append("</li>\n");
                    continue;
                }

                Match ol = OList.Match(line);
                if (ol.Success)
                {
                    flushPara();
                    int indent = ol.Groups[1].Value.Length;
                    if (!inList || !listOrdered || indent != listIndent)
                    {
                        closeList();
                        body.Append("<ol>\n");
                        inList = true; listOrdered = true; listIndent = indent;
                    }
                    body.Append("<li>").Append(Inline(ol.Groups[3].Value)).Append("</li>\n");
                    continue;
                }

                closeList();
                para.Add(line);
            }

            if (inCode)
            {
                body.Append("<pre><code>").Append(Escape(code.ToString())).Append("</code></pre>\n");
            }
            flushPara();
            closeList();

            return "<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\"/>"
                + "<style>"
                + "body{font-family:'Segoe UI',sans-serif;font-size:14px;line-height:1.55;margin:16px 20px;color:#222}"
                + "h1{font-size:26px;border-bottom:1px solid #ddd;padding-bottom:6px}"
                + "h2{font-size:21px;border-bottom:1px solid #eee;padding-bottom:4px}"
                + "h3{font-size:17px} h4,h5,h6{font-size:15px}"
                + "code{background:#f2f2f2;padding:1px 5px;border-radius:3px;font-family:Consolas,monospace;font-size:13px}"
                + "pre{background:#f6f6f6;padding:10px 12px;border-radius:4px;overflow:auto}"
                + "pre code{background:none;padding:0}"
                + "blockquote{border-left:3px solid #ccc;margin:8px 0;padding:2px 12px;color:#555}"
                + "a{color:#0067c0} table{border-collapse:collapse} td,th{border:1px solid #ccc;padding:4px 8px}"
                + "@media (prefers-color-scheme: dark){body{background:#1f1f1f;color:#e6e6e6} code,pre{background:#2d2d2d} a{color:#6cb6ff} blockquote{color:#aaa}}"
                + "</style></head><body>\n" + body.ToString() + "\n</body></html>";
        }

        private static string Escape(string s)
        {
            if (s == null) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        /// <summary>Inline formatting: code spans, images, links, strong/emphasis/strikethrough, bare URLs. Input is raw text.</summary>
        private static string Inline(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            // Extract code spans first so their contents are not further formatted.
            List<string> spans = new List<string>();
            text = CodeSpan.Replace(text, delegate(Match m)
            {
                spans.Add("<code>" + Escape(m.Groups[1].Value) + "</code>");
                return "\uE000" + (spans.Count - 1) + "\uE001";
            });

            // Links/images must be recognised BEFORE escaping (URLs contain ':' and '/').
            List<string> links = new List<string>();
            text = Image.Replace(text, delegate(Match m)
            {
                links.Add("<img alt=\"" + Escape(m.Groups[1].Value) + "\" src=\"" + Escape(m.Groups[2].Value) + "\"/>");
                return "\uE010" + (links.Count - 1) + "\uE011";
            });
            text = Link.Replace(text, delegate(Match m)
            {
                links.Add("<a href=\"" + Escape(m.Groups[2].Value) + "\">" + Escape(m.Groups[1].Value) + "</a>");
                return "\uE010" + (links.Count - 1) + "\uE011";
            });

            text = Escape(text);

            text = Strong1.Replace(text, "<strong>$1</strong>");
            text = Strong2.Replace(text, "<strong>$1</strong>");
            text = Strike.Replace(text, "<del>$1</del>");
            text = Em1.Replace(text, "<em>$1</em>");
            text = Em2.Replace(text, "<em>$1</em>");
            text = Autolink.Replace(text, "<a href=\"$1\">$1</a>");

            for (int i = 0; i < links.Count; i++)
                text = text.Replace("\uE010" + i + "\uE011", links[i]);
            for (int i = 0; i < spans.Count; i++)
                text = text.Replace("\uE000" + i + "\uE001", spans[i]);
            return text;
        }
    }
}
