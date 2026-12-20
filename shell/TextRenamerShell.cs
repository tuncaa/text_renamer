using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using ShellDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

[assembly: ComVisible(false)]
[assembly: AssemblyVersion("1.0.0.0")]

namespace TextRenamerShell
{
    [ComVisible(true)]
    [Guid(ClassId)]
    [ClassInterface(ClassInterfaceType.None)]
    public sealed class ContextMenuExtension : IShellExtInit, IContextMenu
    {
        public const string ClassId = "DB9A6B03-65B5-4169-9D96-899D88D02573";
        private const int S_OK = 0;
        private const int E_FAIL = unchecked((int)0x80004005);
        private const uint CMF_DEFAULTONLY = 0x00000001;
        private const uint MF_BYPOSITION = 0x00000400;
        private const uint MF_STRING = 0x00000000;
        private const uint CF_HDROP = 15;
        private const uint GCS_VERBA = 0;
        private const uint GCS_VERBW = 4;

        private string[] selectedPaths = new string[0];

        public int Initialize(IntPtr pidlFolder, ShellDataObject dataObject, IntPtr hkeyProgID)
        {
            if (dataObject == null)
            {
                selectedPaths = new string[0];
                return E_FAIL;
            }

            try
            {
                selectedPaths = ReadSelectedPaths(dataObject);
                return selectedPaths.Length == 0 ? E_FAIL : S_OK;
            }
            catch (COMException)
            {
                selectedPaths = new string[0];
                return E_FAIL;
            }
        }

        public uint QueryContextMenu(
            IntPtr hmenu,
            uint indexMenu,
            uint idCmdFirst,
            uint idCmdLast,
            uint uFlags)
        {
            if ((uFlags & CMF_DEFAULTONLY) != 0 || selectedPaths.Length == 0)
            {
                return 0;
            }

            if (!InsertMenuW(
                    hmenu,
                    indexMenu,
                    MF_BYPOSITION | MF_STRING,
                    idCmdFirst,
                    "テキストリネーマーで編集..."))
            {
                return 0;
            }

            return 1;
        }

        public int InvokeCommand(IntPtr commandInfoPointer)
        {
            string manifestPath = null;
            try
            {
                CMINVOKECOMMANDINFO commandInfo =
                    (CMINVOKECOMMANDINFO)Marshal.PtrToStructure(
                        commandInfoPointer,
                        typeof(CMINVOKECOMMANDINFO));
                if (commandInfo.lpVerb != IntPtr.Zero)
                {
                    return E_FAIL;
                }

                string scriptPath = Path.Combine(
                    Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
                    "..",
                    "..",
                    "text_renamer.py");
                scriptPath = Path.GetFullPath(scriptPath);
                if (!File.Exists(scriptPath))
                {
                    throw new FileNotFoundException(
                        "text_renamer.py が見つかりません。シェル拡張をツールと同じフォルダーの shell フォルダーに置いてください。",
                        scriptPath);
                }

                manifestPath = Path.Combine(
                    Path.GetTempPath(),
                    "text_renamer_selection_" + Guid.NewGuid().ToString("N") + ".dat");
                using (StreamWriter writer = new StreamWriter(
                    manifestPath,
                    false,
                    new UTF8Encoding(false)))
                {
                    foreach (string selectedPath in selectedPaths)
                    {
                        writer.Write(selectedPath);
                        writer.Write('\0');
                    }
                }

                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = "python";
                startInfo.Arguments = QuoteArgument(scriptPath) + " --manifest " +
                    QuoteArgument(manifestPath);
                startInfo.WorkingDirectory = Path.GetDirectoryName(scriptPath);
                startInfo.UseShellExecute = true;
                if (Process.Start(startInfo) == null)
                {
                    throw new InvalidOperationException("Python プロセスを起動できませんでした。");
                }

                return S_OK;
            }
            catch (Exception exception)
            {
                if (manifestPath != null && File.Exists(manifestPath))
                {
                    File.Delete(manifestPath);
                }

                MessageBox.Show(
                    exception.Message,
                    "テキストリネーマー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return E_FAIL;
            }
        }

        public int GetCommandString(
            UIntPtr idCmd,
            uint uType,
            IntPtr pReserved,
            IntPtr pszName,
            uint cchMax)
        {
            if (idCmd.ToUInt64() != 0 || pszName == IntPtr.Zero || cchMax == 0)
            {
                return E_FAIL;
            }

            int capacity = cchMax > int.MaxValue ? int.MaxValue : (int)cchMax;
            if (uType == GCS_VERBA)
            {
                byte[] bytes = Encoding.ASCII.GetBytes("text_renamer");
                int count = Math.Min(bytes.Length, capacity - 1);
                Marshal.Copy(bytes, 0, pszName, count);
                Marshal.WriteByte(pszName, count, 0);
                return S_OK;
            }

            if (uType == GCS_VERBW)
            {
                char[] characters = "text_renamer".ToCharArray();
                int count = Math.Min(characters.Length, capacity - 1);
                Marshal.Copy(characters, 0, pszName, count);
                Marshal.WriteInt16(pszName, count * 2, 0);
                return S_OK;
            }

            return E_FAIL;
        }

        private static string[] ReadSelectedPaths(ShellDataObject dataObject)
        {
            FORMATETC format = new FORMATETC();
            format.cfFormat = (short)CF_HDROP;
            format.dwAspect = DVASPECT.DVASPECT_CONTENT;
            format.lindex = -1;
            format.ptd = IntPtr.Zero;
            format.tymed = TYMED.TYMED_HGLOBAL;

            STGMEDIUM medium;
            dataObject.GetData(ref format, out medium);
            try
            {
                uint count = DragQueryFileW(medium.unionmember, 0xFFFFFFFF, null, 0);
                List<string> paths = new List<string>((int)count);
                for (uint i = 0; i < count; i++)
                {
                    uint length = DragQueryFileW(medium.unionmember, i, null, 0);
                    StringBuilder path = new StringBuilder((int)length + 1);
                    if (DragQueryFileW(medium.unionmember, i, path, (uint)path.Capacity) == 0)
                    {
                        throw new IOException("Explorer の選択パスを読み取れませんでした。");
                    }

                    paths.Add(path.ToString());
                }

                return paths.ToArray();
            }
            finally
            {
                ReleaseStgMedium(ref medium);
            }
        }

        private static string QuoteArgument(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CMINVOKECOMMANDINFO
        {
            public uint cbSize;
            public uint fMask;
            public IntPtr hwnd;
            public IntPtr lpVerb;
            public IntPtr lpParameters;
            public IntPtr lpDirectory;
            public int nShow;
            public uint dwHotKey;
            public IntPtr hIcon;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool InsertMenuW(
            IntPtr hMenu,
            uint uPosition,
            uint uFlags,
            uint uIDNewItem,
            string lpNewItem);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint DragQueryFileW(
            IntPtr hDrop,
            uint iFile,
            StringBuilder lpszFile,
            uint cch);

        [DllImport("ole32.dll")]
        private static extern void ReleaseStgMedium(ref STGMEDIUM medium);
    }

    [ComVisible(true)]
    [Guid("000214E8-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellExtInit
    {
        [PreserveSig]
        int Initialize(IntPtr pidlFolder, [MarshalAs(UnmanagedType.Interface)] ShellDataObject dataObject,
            IntPtr hkeyProgID);
    }

    [ComVisible(true)]
    [Guid("000214E4-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IContextMenu
    {
        [PreserveSig]
        uint QueryContextMenu(
            IntPtr hmenu,
            uint indexMenu,
            uint idCmdFirst,
            uint idCmdLast,
            uint uFlags);

        [PreserveSig]
        int InvokeCommand(IntPtr commandInfoPointer);

        [PreserveSig]
        int GetCommandString(
            UIntPtr idCmd,
            uint uType,
            IntPtr pReserved,
            IntPtr pszName,
            uint cchMax);
    }
}
