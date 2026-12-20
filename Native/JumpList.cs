using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Notepad11
{
    /// <summary>
    /// Windows 7+ taskbar Jump List (custom "Recent files" category) via ICustomDestinationList.
    /// Best-effort: any failure is swallowed so the editor itself never depends on it.
    /// </summary>
    internal static class AppJumpList
    {
        public const string AppUserModelID = "mk.Notepad11";

        /// <summary>Last failure message (diagnostics; null when the last update succeeded).</summary>
        public static string LastError;

        private static readonly Guid CLSID_JumpList = new Guid("77F10CF0-3DB5-4966-B520-B7C54FD35ED6"); // CLSID_DestinationList
        private static readonly Guid CLSID_ObjectCollection = new Guid("2D3468C1-36A7-43B6-AC24-D3F02FD9607A");
        private static readonly Guid IID_IObjectArray = new Guid("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9");
        private static readonly Guid IID_IUnknown = new Guid("00000000-0000-0000-C000-000000000046");

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SetCurrentProcessExplicitAppUserModelID(string appID);

        public static void SetProcessAppID()
        {
            try
            {
                if (Environment.OSVersion.Version.Major >= 6 && Environment.OSVersion.Version.Build >= 7600)
                    SetCurrentProcessExplicitAppUserModelID(AppUserModelID);
            }
            catch { }
        }

        /// <summary>Rebuilds the Jump List from the recent-files list (most recent first, max 10, existing files only).</summary>
        public static void Update(List<string> recents)
        {
            ICustomDestinationList list = null;
            IObjectCollection collection = null;
            bool begun = false;
            try
            {
                if (Environment.OSVersion.Version.Major < 6 || Environment.OSVersion.Version.Build < 7600) return;
                if (recents == null || recents.Count == 0) return;

                object raw = Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_JumpList));
                list = (ICustomDestinationList)raw;
                list.SetAppID(AppUserModelID);

                uint maxSlots;
                IntPtr removedPtr;
                Guid iidArray = IID_IObjectArray;
                list.BeginList(out maxSlots, ref iidArray, out removedPtr);
                begun = true;
                HashSet<string> removed = ExtractRemovedPaths(removedPtr);

                List<string> items = new List<string>();
                foreach (string path in recents)
                {
                    if (items.Count >= 10) break;
                    if (string.IsNullOrEmpty(path)) continue;
                    if (removed.Contains(Normalize(path))) continue;
                    string full;
                    try { full = Path.GetFullPath(path); } catch { full = path; }
                    if (!File.Exists(full)) continue;
                    items.Add(full);
                }

                if (items.Count == 0)
                {
                    // Never commit an empty custom list: that would hide the automatic Recent category.
                    list.AbortList();
                    begun = false;
                }
                else
                {
                    collection = (IObjectCollection)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_ObjectCollection));
                    Guid iidItem = IID_IShellItem;
                    foreach (string full in items)
                    {
                        IntPtr itemPtr;
                        SHCreateItemFromParsingName(full, IntPtr.Zero, ref iidItem, out itemPtr);
                        if (itemPtr == IntPtr.Zero) throw new InvalidOperationException("SHCreateItemFromParsingName returned null for " + full);
                        object itemObj = Marshal.GetObjectForIUnknown(itemPtr);
                        int hr = collection.AddObject(itemObj);
                        Marshal.ReleaseComObject(itemObj);
                        Marshal.Release(itemPtr);
                        if (hr != 0) throw new InvalidOperationException("AddObject failed hr=0x" + hr.ToString("X8") + " for " + full);
                    }
                    if (collection.GetCount() == 0) throw new InvalidOperationException("ObjectCollection is empty after adds");
                    list.AppendCategory("Recent files", (IObjectArray)collection);
                    list.CommitList();
                    begun = false;
                }
            }
            catch (Exception ex)
            {
                LastError = ex.GetType().Name + ": " + ex.Message + " | at " + (ex.StackTrace != null ? ex.StackTrace.Split('\n')[0].Trim() : "");
                try { if (begun && list != null) list.AbortList(); } catch { }
            }
            finally
            {
                if (collection != null) { try { Marshal.ReleaseComObject(collection); } catch { } }
                if (list != null) { try { Marshal.ReleaseComObject(list); } catch { } }
            }
        }

        private static readonly Guid IID_IShellItem = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName([MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr pbc, ref Guid riid, out IntPtr ppv);

        // NOTE: SHAddToRecentDocs(SHARD_SHELLITEM) was tested and crashes this process
        // (access violation inside shell32), so recent documents are NOT registered that way.

        private static string Normalize(string path)
        {
            try { return Path.GetFullPath(path).ToLowerInvariant(); } catch { return (path ?? "").ToLowerInvariant(); }
        }

        private static HashSet<string> ExtractRemovedPaths(IntPtr arrayPtr)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (arrayPtr == IntPtr.Zero) return result;
            object raw = null;
            try
            {
                raw = Marshal.GetObjectForIUnknown(arrayPtr);
                IObjectArray arr = raw as IObjectArray;
                if (arr == null) return result;
                uint count = arr.GetCount();
                Guid iidUnknown = IID_IUnknown;
                for (uint i = 0; i < count; i++)
                {
                    object item = arr.GetAt(i, ref iidUnknown);
                    if (item == null) continue;
                    IShellItem shellItem = item as IShellItem;
                    if (shellItem != null)
                    {
                        string p = shellItem.GetDisplayName(1);
                        if (!string.IsNullOrEmpty(p)) result.Add(Normalize(p));
                    }
                    IShellLinkW link = item as IShellLinkW;
                    if (link != null)
                    {
                        StringBuilder sb = new StringBuilder(1024);
                        link.GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
                        string p = sb.ToString();
                        if (!string.IsNullOrEmpty(p)) result.Add(Normalize(p));
                    }
                    try { Marshal.ReleaseComObject(item); } catch { }
                }
            }
            catch { }
            finally
            {
                if (raw != null) { try { Marshal.ReleaseComObject(raw); } catch { } }
                Marshal.Release(arrayPtr);
            }
            return result;
        }

        [ComImport]
        [Guid("6332DEBF-87B5-4670-90C0-5E57B408A49E")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ICustomDestinationList
        {
            void DeleteList([MarshalAs(UnmanagedType.LPWStr)] string appId);
            void BeginList(out uint maxSlots, ref Guid riid, out IntPtr removedArray);
            void AppendCategory([MarshalAs(UnmanagedType.LPWStr)] string category, IObjectArray items);
            void AppendKnownCategory(uint knownCategory);
            void AddUserTasks(IObjectArray tasks);
            void CommitList();
            void GetRemovedDestinations(ref Guid riid, out IntPtr removedArray);
            void SetAppID([MarshalAs(UnmanagedType.LPWStr)] string appId);
            void AbortList();
        }

        [ComImport]
        [Guid("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IObjectArray
        {
            uint GetCount();
            [return: MarshalAs(UnmanagedType.IUnknown)]
            object GetAt(uint index, ref Guid riid);
        }

        [ComImport]
        [Guid("5632B1A4-E38A-400A-928A-D4CD63230295")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IObjectCollection
        {
            uint GetCount();
            [return: MarshalAs(UnmanagedType.IUnknown)]
            object GetAt(uint index, ref Guid riid);
            [PreserveSig]
            int AddObject([MarshalAs(UnmanagedType.IUnknown)] object obj);
            [PreserveSig]
            int Clear();
            [PreserveSig]
            int RemoveObjectAt(uint index);
        }

        [ComImport]
        [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            [return: MarshalAs(UnmanagedType.LPWStr)]
            string GetDisplayName(uint sigdnName);
            uint GetAttributes(uint sfgaoMask);
            int Compare(IShellItem psi, uint hint, out int piOrder);
            IntPtr BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid);
            IntPtr GetParent();
            IntPtr GetUIObjectOf(IntPtr hwndOwner, uint cidl, IntPtr apidl, ref Guid riid);
            void GetIdList(out IntPtr ppidl);
            void SetIdList(IntPtr pidl);
            void GetMD5(out IntPtr pmd5);
        }

        [ComImport]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
            void GetPIDList(out IntPtr ppidl);
            void SetPIDList(IntPtr pidl);
            void GetSearchPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszPath, int cchPath);
            void SetSearchPath([MarshalAs(UnmanagedType.LPWStr)] string pszPath);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short phk);
            void SetHotkey(short wHotKey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
            void Resolve(IntPtr hwnd, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }
    }
}
