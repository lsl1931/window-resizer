using System;

namespace WindowResizer.Application.WindowAdjustment
{
    internal sealed class WindowSnapshot
    {
        public readonly IntPtr Handle;
        public readonly string Title;
        public readonly string ProcessName;
        public readonly string ExecutablePath;
        public readonly int Width;
        public readonly int Height;

        public WindowSnapshot(IntPtr handle, string title, string processName,
            int width, int height, string executablePath)
        {
            Handle = handle;
            Title = title;
            ProcessName = processName;
            Width = width;
            Height = height;
            ExecutablePath = executablePath ?? "";
        }
    }
}
