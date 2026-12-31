using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using WindowResizer.Application.Ports;

namespace WindowResizer.Platform.Windows
{
    internal sealed class ShellIconCache : IWindowIconSource
    {
        private readonly Dictionary<string, Image> cache =
            new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly object sync = new object();

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes,
            ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
        }

        private const uint SHGFI_ICON = 0x100;
        private const uint SHGFI_LARGEICON = 0x0;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x10;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x80;

        public Image ForFile(string executablePath)
        {
            return GetCached(executablePath, false);
        }

        public Image ForFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            return GetCached("attr:" + fileName.ToLowerInvariant(), true, fileName);
        }

        private Image GetCached(string key, bool useAttr, string lookupName = null)
        {
            string path = lookupName ?? key;
            if (string.IsNullOrEmpty(path)) return null;
            lock (sync)
            {
                Image found;
                if (cache.TryGetValue(key, out found)) return found;
                Image icon = LoadLargeIcon(path, useAttr);
                cache[key] = icon;
                return icon;
            }
        }

        private static Image LoadLargeIcon(string path, bool useAttr)
        {
            try
            {
                SHFILEINFO info = new SHFILEINFO();
                uint flags = SHGFI_ICON | SHGFI_LARGEICON | (useAttr ? SHGFI_USEFILEATTRIBUTES : 0u);
                IntPtr result = SHGetFileInfo(path, FILE_ATTRIBUTE_NORMAL, ref info,
                    (uint)Marshal.SizeOf(typeof(SHFILEINFO)), flags);
                if (result != IntPtr.Zero && info.hIcon != IntPtr.Zero)
                {
                    try
                    {
                        using (Icon ico = Icon.FromHandle(info.hIcon))
                            return new Bitmap(ico.ToBitmap(), new Size(32, 32));
                    }
                    finally { DestroyIcon(info.hIcon); }
                }
            }
            catch { }
            return null;
        }

        public void Clear()
        {
            lock (sync)
            {
                foreach (KeyValuePair<string, Image> pair in cache)
                    if (pair.Value != null) pair.Value.Dispose();
                cache.Clear();
            }
        }
    }
}
