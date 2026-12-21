using System;
using System.Runtime.InteropServices;

/// <summary>Opens the native Windows file picker in both the Editor and desktop player.</summary>
internal static class WindowsFilePicker
{
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    // OPENFILENAMEW layout. The path and filter use UTF-16, including non-Latin filenames.
    [StructLayout(LayoutKind.Sequential)]
    private struct OpenFileName
    {
        public int size;
        public IntPtr owner;
        public IntPtr instance;
        public IntPtr filter;
        public IntPtr customFilter;
        public int customFilterSize;
        public int filterIndex;
        public IntPtr file;
        public int fileSize;
        public IntPtr fileTitle;
        public int fileTitleSize;
        public IntPtr initialDirectory;
        public IntPtr title;
        public int flags;
        public ushort fileOffset;
        public ushort extensionOffset;
        public IntPtr defaultExtension;
        public IntPtr userData;
        public IntPtr hook;
        public IntPtr template;
        public IntPtr reserved;
        public int reservedSize;
        public int flagsEx;
    }

    [DllImport("comdlg32.dll", ExactSpelling = true)]
    private static extern bool GetOpenFileNameW(ref OpenFileName dialog);

    [DllImport("comdlg32.dll")]
    private static extern int CommDlgExtendedError();

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();
#endif

    /// <summary>Returns null when the player cancels without selecting a file.</summary>
    public static string Open(bool isMidi)
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        const int capacity = 32768;
        const int explorer = 0x80000;
        const int fileMustExist = 0x1000;
        const int pathMustExist = 0x800;
        const int keepDirectory = 0x8;
        const int hideReadOnly = 0x4;
        string filter = isMidi
            ? "MIDI files (*.mid, *.midi, *.mid.bytes)\0*.mid;*.midi;*.mid.bytes\0\0"
            : "Background images (*.png, *.jpg, *.jpeg)\0*.png;*.jpg;*.jpeg\0\0";

        var dialog = new OpenFileName
        {
            size = Marshal.SizeOf<OpenFileName>(),
            owner = GetActiveWindow(),
            filterIndex = 1,
            fileSize = capacity,
            flags = explorer | fileMustExist | pathMustExist | keepDirectory | hideReadOnly
        };

        try
        {
            dialog.file = Marshal.AllocHGlobal(capacity * sizeof(char));
            Marshal.WriteInt16(dialog.file, 0);
            dialog.filter = Marshal.StringToHGlobalUni(filter);
            if (GetOpenFileNameW(ref dialog))
            {
                return Marshal.PtrToStringUni(dialog.file);
            }

            int error = CommDlgExtendedError();
            if (error != 0)
            {
                throw new InvalidOperationException($"Could not open the file picker (Windows error {error}).");
            }

            return null;
        }
        finally
        {
            Marshal.FreeHGlobal(dialog.file);
            Marshal.FreeHGlobal(dialog.filter);
        }
#else
        throw new PlatformNotSupportedException("File selection requires Windows.");
#endif
    }
}
