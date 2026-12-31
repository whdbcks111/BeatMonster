#if UNITY_STANDALONE_WIN

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace SFB
{
    // Windows 플레이어에서도 SFB의 같은 인터페이스를 쓴다. 게임 창을 소유자로 넘겨 전체 화면에서 복귀하게 한다.
    public class StandaloneFileBrowserWindows : IStandaloneFileBrowser
    {
        private const int Capacity = 32768;
        private const uint HideReadOnly = 0x00000004, NoChangeDir = 0x00000008, AllowMultiSelect = 0x00000200,
            PathMustExist = 0x00000800, FileMustExist = 0x00001000, Explorer = 0x00080000, NoTestFileCreate = 0x00010000;

        // OPENFILENAMEW의 포인터 크기는 실행 환경에 맞춘다. 크기와 문자열 길이는 각각 바이트와 UTF-16 문자 수다.
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FileDialog
        {
            public int Size;
            public IntPtr Owner, Instance, Filter, CustomFilter;
            public int CustomLimit, FilterIndex;
            public IntPtr File;
            public int FileLimit;
            public IntPtr FileTitle;
            public int TitleLimit;
            public string Directory, Title;
            public uint Flags;
            public ushort NameOffset, ExtensionOffset;
            public IntPtr DefaultExtension;
            public IntPtr Data, Hook, Template, Reserved;
            public uint ReservedValue, FlagsEx;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        private static extern bool GetOpenFileNameW(ref FileDialog dialog);

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        private static extern bool GetSaveFileNameW(ref FileDialog dialog);

        [DllImport("comdlg32.dll")]
        private static extern uint CommDlgExtendedError();

        private static string Filter(ExtensionFilter[] filters)
        {
            var fields = new List<string>();
            if (filters != null)
            {
                foreach (var item in filters)
                {
                    if (item.Extensions == null) continue;
                    var masks = new List<string>();
                    foreach (var ext in item.Extensions)
                    {
                        if (string.IsNullOrWhiteSpace(ext)) continue;
                        var suffix = ext.Trim().TrimStart('*', '.');
                        masks.Add(suffix.Length == 0 ? "*.*" : "*." + suffix);
                    }
                    if (masks.Count == 0) continue;
                    var pattern = string.Join(";", masks);
                    fields.Add(string.IsNullOrEmpty(item.Name) ? pattern : $"{item.Name} ({pattern})");
                    fields.Add(pattern);
                }
            }
            // 항목 사이에는 널 하나, 전체 목록 끝에는 널 두 개가 필요하다.
            return fields.Count == 0 ? "모든 파일\0*.*\0\0" : string.Join("\0", fields) + "\0\0";
        }

        private static string[] Paths(char[] buffer)
        {
            var first = Array.IndexOf(buffer, '\0');
            if (first <= 0) return Array.Empty<string>();
            var path = new string(buffer, 0, first);
            // 여러 파일을 골랐을 때만 첫 항목이 폴더이고 나머지가 파일 이름이다.
            if (first + 1 >= buffer.Length || buffer[first + 1] == 0) return new[] { path };
            var paths = new List<string>();
            for (var i = first + 1; i < buffer.Length && buffer[i] != 0;)
            {
                var end = Array.IndexOf(buffer, '\0', i);
                if (end < 0) throw new InvalidDataException("파일 이름이 너무 깁니다.");
                paths.Add(Path.Combine(path, new string(buffer, i, end - i)));
                i = end + 1;
            }
            return paths.ToArray();
        }

        private static string[] Pick(string title, string directory, ExtensionFilter[] extensions,
            bool multiple, bool save, string proposed)
        {
            var buffer = new char[Capacity];
            if (!string.IsNullOrEmpty(proposed)) proposed.CopyTo(0, buffer, 0, proposed.Length);
            var filter = Filter(extensions);
            var dialog = new FileDialog
            {
                Size = Marshal.SizeOf<FileDialog>(),
                Owner = GetActiveWindow(),
                Directory = System.IO.Directory.Exists(directory) ? Path.GetFullPath(directory) : null,
                Title = title,
                FileLimit = buffer.Length,
                FilterIndex = 1,
                Flags = Explorer | NoChangeDir | HideReadOnly | PathMustExist |
                    (save ? NoTestFileCreate : FileMustExist) | (multiple ? AllowMultiSelect : 0u)
            };
            var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                dialog.File = handle.AddrOfPinnedObject();
                dialog.Filter = Marshal.StringToHGlobalUni(filter);
                var ok = save ? GetSaveFileNameW(ref dialog) : GetOpenFileNameW(ref dialog);
                if (ok)
                {
                    // 한 파일을 고르면 기본 이름보다 짧은 경로 뒤에 원래 글자가 남을 수 있다.
                    if (!multiple) return new[] { Marshal.PtrToStringUni(dialog.File) };
                    return Paths(buffer);
                }
                var error = CommDlgExtendedError();
                if (error != 0) throw new IOException($"Windows 파일 창을 열 수 없습니다. 오류 {error:X}");
                return Array.Empty<string>();
            }
            finally
            {
                Marshal.FreeHGlobal(dialog.Filter);
                handle.Free();
            }
        }

        public string[] OpenFilePanel(string title, string directory, ExtensionFilter[] extensions, bool multiselect) =>
            Pick(title, directory, extensions, multiselect, false, null);

        private static string SaveName(string name, string extension)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(extension) || Path.HasExtension(name)) return name;
            return name + "." + extension;
        }

        public string SaveFilePanel(string title, string directory, string defaultName, ExtensionFilter[] extensions)
        {
            // lpstrDefExt는 긴 확장자를 세 글자로 잘라 낸다. .json과 .bmstage는 선택이 끝난 뒤 직접 붙인다.
            var extension = extensions is { Length: > 0 } && extensions[0].Extensions is { Length: > 0 }
                ? extensions[0].Extensions[0]?.TrimStart('*', '.') : null;
            if (!string.IsNullOrEmpty(defaultName) && !string.IsNullOrEmpty(extension) &&
                !defaultName.EndsWith("." + extension, StringComparison.OrdinalIgnoreCase))
                defaultName += "." + extension;
            var files = Pick(title, directory, extensions, false, true, defaultName);
            return files.Length == 0 ? string.Empty : SaveName(files[0], extension);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BrowseInfo
        {
            public IntPtr Owner, Root, DisplayName;
            public string Title;
            public uint Flags;
            public BrowseCallback Callback;
            public IntPtr Data;
            public int Icon;
        }

        private delegate int BrowseCallback(IntPtr window, uint message, IntPtr param, IntPtr data);

        [DllImport("shell32.dll", ExactSpelling = true)]
        private static extern IntPtr SHBrowseForFolderW(ref BrowseInfo info);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern bool SHGetPathFromIDListEx(IntPtr id, [Out] char[] path, uint count, uint flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr SendMessageW(IntPtr window, uint message, IntPtr param, IntPtr data);

        [AOT.MonoPInvokeCallback(typeof(BrowseCallback))]
        private static int StartFolder(IntPtr window, uint message, IntPtr param, IntPtr data)
        {
            // 이 폴더 선택기가 만들어진 뒤에만 시작 위치를 지정한다.
            const uint initialized = 1, setSelection = 0x467;
            if (message == initialized && data != IntPtr.Zero)
                SendMessageW(window, setSelection, new IntPtr(1), data);
            return 0;
        }

        // 기존 Windows용 폴더 선택기처럼 한 폴더를 고른다.
        public string[] OpenFolderPanel(string title, string directory, bool multiselect)
        {
            const uint fileSystemOnly = 1, editBox = 0x10;
            var info = new BrowseInfo
            {
                Owner = GetActiveWindow(), Title = title, Flags = fileSystemOnly | editBox, Callback = StartFolder
            };
            var id = IntPtr.Zero;
            try
            {
                if (Directory.Exists(directory)) info.Data = Marshal.StringToHGlobalUni(Path.GetFullPath(directory));
                info.DisplayName = Marshal.AllocHGlobal(260 * sizeof(char));
                id = SHBrowseForFolderW(ref info);
                if (id == IntPtr.Zero) return Array.Empty<string>();
                var path = new char[Capacity];
                if (!SHGetPathFromIDListEx(id, path, (uint)path.Length, 0))
                    throw new IOException("선택한 폴더의 경로를 읽을 수 없습니다.");
                return new[] { new string(path, 0, Array.IndexOf(path, '\0')) };
            }
            finally
            {
                Marshal.FreeCoTaskMem(id);
                Marshal.FreeHGlobal(info.Data);
                Marshal.FreeHGlobal(info.DisplayName);
            }
        }

        public void OpenFilePanelAsync(string title, string directory, ExtensionFilter[] extensions,
            bool multiselect, Action<string[]> cb) => cb(OpenFilePanel(title, directory, extensions, multiselect));

        public void SaveFilePanelAsync(string title, string directory, string defaultName,
            ExtensionFilter[] extensions, Action<string> cb) => cb(SaveFilePanel(title, directory, defaultName, extensions));

        public void OpenFolderPanelAsync(string title, string directory, bool multiselect, Action<string[]> cb) =>
            cb(OpenFolderPanel(title, directory, multiselect));
    }
}

#endif
