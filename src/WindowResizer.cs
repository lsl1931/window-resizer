using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace WindowResizer
{
    public static class Geometry
    {
        public static Size Fit43(Rectangle area, int margin = 16)
        {
            int height = (area.Height - margin * 2) & ~1;
            int width = (height * 4 / 3) & ~1;
            int maxWidth = (area.Width - margin * 2) & ~1;
            if (width > maxWidth)
            {
                width = maxWidth;
                height = (width * 3 / 4) & ~1;
            }
            return new Size(width, height);
        }

        public static Rectangle CenterIn(Rectangle area, Rectangle window)
        {
            int x = area.Left + (area.Width - window.Width) / 2;
            int y = area.Top + (area.Height - window.Height) / 2;
            return new Rectangle(Math.Max(area.Left, x), Math.Max(area.Top, y),
                window.Width, window.Height);
        }

        public static Rectangle TargetRect(Rectangle area, Rectangle window,
            int width, int height, bool center)
        {
            Rectangle sized = new Rectangle(window.Left, window.Top, width, height);
            return center ? CenterIn(area, sized) : sized;
        }

        public static bool ExceedsWorkArea(Rectangle area, int width, int height)
        {
            return width > area.Width || height > area.Height;
        }
    }

    internal sealed class WindowItem
    {
        public readonly IntPtr Handle;
        public readonly string Title;
        public WindowItem(IntPtr handle, string title) { Handle = handle; Title = title; }
        public override string ToString() { return Title; }
    }

    internal static class Native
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
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y,
            int width, int height, uint flags);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute,
            out int value, int size);
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        internal static void EnableDpiAwareness()
        {
            try { SetProcessDPIAware(); } catch { }
        }

        internal static List<WindowItem> EnumerateWindows(IntPtr ownWindow)
        {
            List<WindowItem> result = new List<WindowItem>();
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
                result.Add(new WindowItem(hwnd, title.ToString()));
                return true;
            }, IntPtr.Zero);
            return result;
        }

        internal static Rectangle WorkArea(IntPtr hwnd)
        {
            return Screen.FromHandle(hwnd).WorkingArea;
        }

        internal static bool IsResponsive(IntPtr hwnd)
        {
            IntPtr result;
            return SendMessageTimeout(hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero,
                SMTO_ABORTIFHUNG, 400, out result) != IntPtr.Zero;
        }

        internal static bool WindowExists(IntPtr hwnd)
        {
            return IsWindow(hwnd);
        }

        internal static Rectangle WindowBounds(IntPtr hwnd)
        {
            if (IsIconic(hwnd) || IsZoomed(hwnd)) ShowWindow(hwnd, SW_RESTORE);
            RECT rect;
            GetWindowRect(hwnd, out rect);
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }

        internal static bool Move(IntPtr hwnd, Rectangle target)
        {
            return SetWindowPos(hwnd, IntPtr.Zero, target.Left, target.Top,
                target.Width, target.Height, SWP_NOZORDER | SWP_NOACTIVATE);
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

    internal sealed class MainForm : Form
    {
        private readonly ListBox windowList = new ListBox();
        private readonly Label status = new Label();
        private readonly Button centerButton = new Button();
        private readonly Button fitButton = new Button();

        internal MainForm()
        {
            Text = "窗口居中";
            ClientSize = new Size(420, 340);
            MinimumSize = new Size(360, 280);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);

            status.AutoSize = false;
            status.Dock = DockStyle.Bottom;
            status.Height = 30;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.Padding = new Padding(8, 0, 8, 0);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Bottom;
            buttons.Height = 50;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Padding = new Padding(8);

            Button refresh = MakeButton("刷新", 80);
            refresh.Click += delegate { RefreshList(); };
            centerButton.Text = "仅居中";
            centerButton.Width = 90;
            centerButton.Click += delegate { Apply(false); };
            fitButton.Text = "4:3 居中";
            fitButton.Width = 100;
            fitButton.Click += delegate { Apply(true); };
            buttons.Controls.Add(fitButton);
            buttons.Controls.Add(centerButton);
            buttons.Controls.Add(refresh);

            windowList.Dock = DockStyle.Fill;
            windowList.IntegralHeight = false;
            windowList.DoubleClick += delegate { Apply(false); };

            Controls.Add(windowList);
            Controls.Add(status);
            Controls.Add(buttons);
            Shown += delegate { RefreshList(); };
        }

        private static Button MakeButton(string text, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = width;
            button.Height = 30;
            button.Margin = new Padding(6, 0, 0, 0);
            return button;
        }

        private void RefreshList()
        {
            IntPtr own = Handle;
            windowList.BeginUpdate();
            try
            {
                windowList.Items.Clear();
                foreach (WindowItem item in Native.EnumerateWindows(own)) windowList.Items.Add(item);
            }
            finally { windowList.EndUpdate(); }
            SetStatus("共有 " + windowList.Items.Count + " 个可调整窗口");
        }

        private void Apply(bool fit43)
        {
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null)
            {
                SetStatus("请先选择一个窗口", true);
                return;
            }
            if (!Native.WindowExists(item.Handle) || !Native.IsResponsive(item.Handle))
            {
                RefreshList();
                SetStatus("所选窗口已关闭或无响应，请重新选择", true);
                return;
            }
            Rectangle window = Native.WindowBounds(item.Handle);
            Rectangle area = Native.WorkArea(item.Handle);
            int width = window.Width;
            int height = window.Height;
            if (fit43)
            {
                Size fit = Geometry.Fit43(area);
                width = fit.Width;
                height = fit.Height;
            }
            Rectangle target = Geometry.CenterIn(area,
                new Rectangle(window.Left, window.Top, width, height));
            if (!Native.Move(item.Handle, target))
            {
                SetStatus("调整失败，窗口可能已关闭", true);
                return;
            }
            SetStatus("已" + (fit43 ? "调整为 4:3 并居中" : "居中，原尺寸保持不变"));
        }

        private void SetStatus(string text, bool error = false)
        {
            status.Text = text;
            status.ForeColor = error ? Color.Firebrick : SystemColors.ControlText;
        }
    }

#if !TEST
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Native.EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
#endif
}