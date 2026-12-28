using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Checks GitHub Releases for a newer Notepad 11 version. Never throws; null result means "no news".</summary>
    public static class UpdateChecker
    {
        public const string Repo = "mohith-krishnaa/Notepad11";
        public const string ReleasesUrl = "https://github.com/" + Repo + "/releases";

        /// <summary>Returns the latest release tag (e.g. "v1.2.0") or null when unavailable/up to date is unknown.</summary>
        public static string FetchLatestTag()
        {
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + Repo + "/releases/latest");
                req.Method = "GET";
                req.Accept = "application/vnd.github+json";
                req.UserAgent = "Notepad11-UpdateCheck/1.0";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string json = r.ReadToEnd();
                    int i = json.IndexOf("\"tag_name\"", StringComparison.OrdinalIgnoreCase);
                    if (i < 0) return null;
                    int q1 = json.IndexOf('"', i + "\"tag_name\"".Length);
                    if (q1 < 0) return null;
                    int q2 = json.IndexOf('"', q1 + 1);
                    if (q2 < 0 || q2 <= q1 + 1) return null;
                    return json.Substring(q1 + 1, q2 - q1 - 1).Trim();
                }
            }
            catch { return null; }
        }

        /// <summary>Compares two dotted version tags like "v1.2.0" vs "1.1.0". Returns &gt;0 when a is newer.</summary>
        public static int CompareTags(string a, string b)
        {
            int[] pa = Parse(a);
            int[] pb = Parse(b);
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int va = i < pa.Length ? pa[i] : 0;
                int vb = i < pb.Length ? pb[i] : 0;
                if (va != vb) return va.CompareTo(vb);
            }
            return 0;
        }

        private static int[] Parse(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return new int[0];
            string t = tag.Trim().TrimStart('v', 'V');
            string[] parts = t.Split('.');
            int[] nums = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int n;
                string digits = "";
                foreach (char c in parts[i]) { if (char.IsDigit(c)) digits += c; else break; }
                nums[i] = int.TryParse(digits, out n) ? n : 0;
            }
            return nums;
        }

        /// <summary>Current assembly version (e.g. "1.1.0.0").</summary>
        public static string CurrentVersion()
        {
            try { return Application.ProductVersion ?? "1.0.0.0"; }
            catch { return "1.0.0.0"; }
        }

        /// <summary>Runs the check on a background thread and reports back on the UI thread via callback.</summary>
        public static void CheckAsync(Control uiTarget, Action<string> onResult)
        {
            Thread t = new Thread((ThreadStart)delegate
            {
                string tag = FetchLatestTag();
                string result = null;
                if (!string.IsNullOrEmpty(tag) && CompareTags(tag, CurrentVersion()) > 0) result = tag;
                try
                {
                    if (uiTarget != null && uiTarget.IsHandleCreated && !uiTarget.IsDisposed)
                        uiTarget.BeginInvoke(new Action(delegate { try { onResult(result); } catch { } }));
                    else onResult(result);
                }
                catch { }
            });
            t.IsBackground = true;
            t.Name = "Notepad11.UpdateCheck";
            t.Start();
        }
    }
}
