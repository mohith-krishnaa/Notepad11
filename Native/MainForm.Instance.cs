using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Notepad11
{
    public sealed partial class MainForm
    {
        // =====================================================================================
        //  Single-instance forwarding (named pipe) + taskbar Jump List
        // =====================================================================================

        /// <summary>Background listener: later launches send their file paths here instead of starting a new window.</summary>
        private void StartInstanceServer()
        {
            Thread t = new Thread((ThreadStart)delegate
            {
                while (!closing && !IsDisposed)
                {
                    try
                    {
                        using (NamedPipeServerStream server = new NamedPipeServerStream(Program.PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
                        {
                            server.WaitForConnection();
                            List<string> paths = new List<string>();
                            using (StreamReader r = new StreamReader(server, Encoding.UTF8))
                            {
                                string line;
                                while ((line = r.ReadLine()) != null)
                                {
                                    if (line.Length == 0) break;
                                    paths.Add(line);
                                }
                            }
                            List<string> copy = paths;
                            try { BeginInvoke(new Action(delegate { HandleExternalFiles(copy); })); }
                            catch { }
                        }
                    }
                    catch
                    {
                        try { Thread.Sleep(200); } catch { }
                    }
                }
            });
            t.IsBackground = true;
            t.Name = "Notepad11.InstanceListener";
            t.Start();
        }

        private void HandleExternalFiles(List<string> paths)
        {
            try
            {
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                bool opened = false;
                if (paths != null)
                {
                    foreach (string p in paths)
                    {
                        if (string.IsNullOrWhiteSpace(p)) continue;
                        string full = p.Trim().Trim('"');
                        try { full = Path.GetFullPath(full); } catch { }
                        if (File.Exists(full)) { OpenFile(full); opened = true; }
                    }
                }
                Show();
                Activate();
                try { NativeMethods.SetForegroundWindow(Handle); } catch { }
                FocusEditor();
                RefreshJumpList();
                if (opened) ShowToast("Opened in the existing window");
            }
            catch { }
        }

        /// <summary>Publishes the recent-files list to the Windows taskbar Jump List (best effort).</summary>
        private void RefreshJumpList()
        {
            try { AppJumpList.Update(new List<string>(settings.RecentFiles)); }
            catch { }
        }
    }
}
