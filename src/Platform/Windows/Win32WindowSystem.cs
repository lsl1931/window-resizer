using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using WindowResizer.Application.Ports;
using WindowResizer.Application.WindowAdjustment;

namespace WindowResizer.Platform.Windows
{
    internal sealed class Win32WindowSystem : IWindowSystem
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x80;
        private const uint WM_NULL = 0;
        private const uint SMTO_ABORTIFHUNG = 2;
        private const uint SWP_NOZORDER = 4;
        private const uint SWP_NOACTIVATE = 0x10;
        private const int SW_RESTORE = 9;
        private const int DWMWA_CLOAKED = 14;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int maxCount);
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint message, IntPtr wParam,
            IntPtr lParam, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hwnd, int command);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y,
            int width, int height, uint flags);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute,
            out int value, int size);
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        public static void EnableDpiAwareness()
        {
            // 优先 PerMonitorV2（Win10 1703+），跨屏拖动时按显示器缩放；失败回退系统 DPI 感知。
            try
            {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch { }
            try { SetProcessDPIAware(); } catch { }
        }

        public IList<WindowSnapshot> EnumerateWindows(IntPtr ownWindow)
        {
            List<WindowSnapshot> result = new List<WindowSnapshot>();
            IntPtr shell = GetShellWindow();
            EnumWindows(delegate(IntPtr hwnd, IntPtr unused)
            {
                if (hwnd == ownWindow || hwnd == shell || !IsWindowVisible(hwnd)) return true;
                int length = GetWindowTextLength(hwnd);
                if (length == 0 || (GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0)
                    return true;
                if (IsCloaked(hwnd)) return true;
                RECT rect;
                if (!GetWindowRect(hwnd, out rect)) return true;
                if (rect.Right - rect.Left < 120 || rect.Bottom - rect.Top < 80) return true;
                StringBuilder title = new StringBuilder(length + 1);
                GetWindowText(hwnd, title, title.Capacity);
                string processName = "";
                string exePath = "";
                uint processId;
                GetWindowThreadProcessId(hwnd, out processId);
                try
                {
                    Process p = Process.GetProcessById((int)processId);
                    processName = p.ProcessName + ".exe";
                    try { exePath = p.MainModule != null ? p.MainModule.FileName : ""; }
                    catch { }
                }
                catch { }
                result.Add(new WindowSnapshot(hwnd, title.ToString(), processName,
                    rect.Right - rect.Left, rect.Bottom - rect.Top, exePath));
                return true;
            }, IntPtr.Zero);
            return result;
        }

        public Rectangle WorkArea(IntPtr window)
        {
            return Screen.FromHandle(window).WorkingArea;
        }

        public bool IsResponsive(IntPtr window)
        {
            IntPtr result;
            return SendMessageTimeout(window, WM_NULL, IntPtr.Zero, IntPtr.Zero,
                SMTO_ABORTIFHUNG, 400, out result) != IntPtr.Zero;
        }

        public bool Exists(IntPtr window)
        {
            return IsWindow(window);
        }

        public Rectangle WindowBounds(IntPtr window)
        {
            RECT rect;
            GetWindowRect(window, out rect);
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }

        public void RestoreForAction(IntPtr window)
        {
            if (IsIconic(window) || IsZoomed(window)) ShowWindow(window, SW_RESTORE);
        }

        public WindowMoveResult Move(IntPtr window, Rectangle target)
        {
            bool moved = SetWindowPos(window, IntPtr.Zero, target.Left, target.Top,
                target.Width, target.Height, SWP_NOZORDER | SWP_NOACTIVATE);
            if (moved) return new WindowMoveResult(true, WindowMoveFailure.None);

            int error = Marshal.GetLastWin32Error();
            WindowMoveFailure failure = error == 5
                ? WindowMoveFailure.AccessDenied
                : WindowMoveFailure.Unknown;
            return new WindowMoveResult(false, failure);
        }

        private static bool IsCloaked(IntPtr hwnd)
        {
            try
            {
                int value;
                return DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out value, sizeof(int)) == 0
                    && value != 0;
            }
            catch { return false; }
        }
    }
}
