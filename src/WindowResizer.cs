using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("WindowResizer")]
[assembly: AssemblyDescription("窗口分辨率与居中工具")]
[assembly: AssemblyCompany("lsl1931")]
[assembly: AssemblyProduct("窗口分辨率助手")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]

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

    public static class UpdateCheck
    {
        public const string CurrentVersion = "0.2.0";
        public const string LatestReleaseUrl =
            "https://api.github.com/repos/lsl1931/window-resizer/releases/latest";
        public const string ReleasesPageUrl =
            "https://github.com/lsl1931/window-resizer/releases";

        // 返回 0 表示相同，>0 表示 remote 更新，<0 表示 current 更新
        public static int Compare(string current, string remote)
        {
            if (string.IsNullOrEmpty(remote)) return 0;
            long left = ToNumber(Normalize(current));
            long right = ToNumber(Normalize(remote));
            if (left == right) return 0;
            return left > right ? 1 : -1;
        }

        public static string Normalize(string version)
        {
            if (string.IsNullOrEmpty(version)) return "0";
            string text = version.Trim();
            if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase)) text = text.Substring(1);
            int cut = text.IndexOfAny(new char[] { '-', '+', ' ' });
            if (cut >= 0) text = text.Substring(0, cut);
            return text.Length == 0 ? "0" : text;
        }

        // 固定按 4 段展开，段数不足时高位补 0：
        // 0.2 -> 0,0,2,0；0.2.0 -> 0,0,2,0。两者相同，
        // 但 0.2 比 0.2.1 小，能正确反映"更新"。
        private static long ToNumber(string version)
        {
            string[] parts = version.Split('.');
            long value = 0;
            for (int i = 0; i < 4; i++)
            {
                int part = 0;
                if (i < parts.Length && !int.TryParse(parts[i], out part)) part = 0;
                value = value * 1000 + part;
            }
            return value;
        }
    }

    internal static class UpdateService
    {
        private static readonly Regex TagPattern = new Regex("\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        private static readonly Regex NamePattern = new Regex("\"name\"\\s*:\\s*\"([^\"]*)\"");
        private static readonly Regex BodyPattern = new Regex("\"body\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");

        public static string ReadTag(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            Match match = TagPattern.Match(json);
            return match.Success ? Unescape(match.Groups[1].Value) : null;
        }

        public static string ReadName(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            Match match = NamePattern.Match(json);
            return match.Success ? Unescape(match.Groups[1].Value) : null;
        }

        public static string ReadBody(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            Match match = BodyPattern.Match(json);
            return match.Success ? Unescape(match.Groups[1].Value) : null;
        }

        private static string Unescape(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            StringBuilder sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != '\\' || i + 1 >= text.Length) { sb.Append(c); continue; }
                char next = text[++i];
                switch (next)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'u':
                        if (i + 4 < text.Length)
                        {
                            int code;
                            if (int.TryParse(text.Substring(i + 1, 4),
                                System.Globalization.NumberStyles.HexNumber,
                                System.Globalization.CultureInfo.InvariantCulture, out code))
                            {
                                sb.Append((char)code);
                                i += 4;
                                break;
                            }
                        }
                        sb.Append(next);
                        break;
                    default: sb.Append(next); break;
                }
            }
            return sb.ToString();
        }

        public static string FetchLatest()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(UpdateCheck.LatestReleaseUrl);
            request.Method = "GET";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.UserAgent = "WindowResizer/" + UpdateCheck.CurrentVersion;
            request.Accept = "application/vnd.github+json";
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }
    }

    internal sealed class WindowItem
    {
        public readonly IntPtr Handle;
        public readonly string Title;
        public readonly string ProcessName;
        public readonly int Width;
        public readonly int Height;
        public WindowItem(IntPtr handle, string title, string processName, int width, int height)
        {
            Handle = handle;
            Title = title;
            ProcessName = processName;
            Width = width;
            Height = height;
        }
        public string SizeText { get { return Width + "×" + Height; } }
        public override string ToString() { return Title; }
    }

    internal static class Native
    {
        internal static int LastMoveError;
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
                string processName = "";
                uint processId;
                GetWindowThreadProcessId(hwnd, out processId);
                try { processName = Process.GetProcessById((int)processId).ProcessName + ".exe"; }
                catch { }
                result.Add(new WindowItem(hwnd, title.ToString(), processName,
                    rect.Right - rect.Left, rect.Bottom - rect.Top));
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
            LastMoveError = 0;
            bool moved = SetWindowPos(hwnd, IntPtr.Zero, target.Left, target.Top,
                target.Width, target.Height, SWP_NOZORDER | SWP_NOACTIVATE);
            if (!moved) LastMoveError = Marshal.GetLastWin32Error();
            return moved;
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
    internal sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            BackColor = Ui.Card;
            Padding = new Padding(1);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            using (GraphicsPath path = Ui.RoundRect(ClientRectangle, 14))
                Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle border = ClientRectangle;
            border.Width -= 1;
            border.Height -= 1;
            using (GraphicsPath path = Ui.RoundRect(border, 14))
            using (Pen pen = new Pen(Ui.Line))
                e.Graphics.DrawPath(pen, path);
        }
    }

    internal sealed class PillLabel : Label
    {
        private Color lineColor;

        public PillLabel(string text, float size, Color fore, Color back, Color line)
        {
            AutoSize = false;
            Text = text;
            TextAlign = ContentAlignment.MiddleCenter;
            Font = Ui.Font(size);
            ForeColor = fore;
            BackColor = back;
            lineColor = line;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetTone(Color fore, Color back, Color line)
        {
            ForeColor = fore;
            BackColor = back;
            lineColor = line;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color back = Parent != null ? Parent.BackColor : Ui.Card;
            if (back.A == 255)
                using (SolidBrush brush = new SolidBrush(back))
                    pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = ClientRectangle;
            bounds.Width -= 1;
            bounds.Height -= 1;
            using (GraphicsPath path = Ui.RoundRect(bounds, bounds.Height / 2))
            using (SolidBrush fill = new SolidBrush(BackColor))
            using (Pen pen = new Pen(lineColor))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class FieldPanel : Panel
    {
        private readonly TextBox input;
        private readonly Label caption;
        private readonly Label unit;

        public FieldPanel(string captionText, string unitText, TextBox textBox)
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            Dock = DockStyle.Fill;
            Margin = new Padding(0);
            Padding = new Padding(12, 6, 12, 6);

            input = textBox;
            input.BorderStyle = BorderStyle.None;
            input.TextAlign = HorizontalAlignment.Right;
            input.Font = Ui.Font(17F, FontStyle.Bold);
            input.ForeColor = Ui.Text;
            input.BackColor = Color.White;
            input.Margin = new Padding(0);
            input.Dock = DockStyle.Fill;
            input.MinimumSize = new Size(0, 28);
            input.GotFocus += delegate { Invalidate(); };
            input.LostFocus += delegate { Invalidate(); };
            input.EnabledChanged += delegate { ApplyTone(); };

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.Margin = new Padding(0);
            grid.BackColor = Color.Transparent;
            grid.ColumnCount = 2;
            grid.RowCount = 2;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            caption = Ui.Label(captionText, 8.5F, Ui.Muted);
            caption.Anchor = AnchorStyles.Left;
            caption.Margin = new Padding(0);
            unit = Ui.Label(unitText, 8.5F, Ui.Muted);
            unit.Anchor = AnchorStyles.Right;
            unit.Margin = new Padding(0);
            grid.Controls.Add(caption, 0, 0);
            grid.Controls.Add(unit, 1, 0);
            grid.Controls.Add(input, 0, 1);
            grid.SetColumnSpan(input, 2);
            Controls.Add(grid);
            ApplyTone();
        }

        private void ApplyTone()
        {
            bool on = input.Enabled;
            BackColor = on ? Color.White : Ui.Soft;
            input.BackColor = BackColor;
            input.ForeColor = on ? Ui.Text : Ui.Subtle;
            caption.ForeColor = on ? Ui.Muted : Ui.Subtle;
            unit.ForeColor = caption.ForeColor;
            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            using (GraphicsPath path = Ui.RoundRect(ClientRectangle, 10))
                Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle border = ClientRectangle;
            border.Width -= 1;
            border.Height -= 1;
            bool focused = input.Focused;
            Color line = focused ? Ui.Accent : (input.Enabled ? Ui.LineStrong : Ui.Line);
            using (GraphicsPath path = Ui.RoundRect(border, 10))
            using (Pen pen = new Pen(line))
                e.Graphics.DrawPath(pen, path);
            if (focused)
            {
                Rectangle inner = border;
                inner.Inflate(-1, -1);
                using (GraphicsPath path = Ui.RoundRect(inner, 9))
                using (Pen pen = new Pen(Color.FromArgb(70, Ui.Accent)))
                    e.Graphics.DrawPath(pen, path);
            }
        }
    }

    internal sealed class SwitchCheck : Control
    {
        private bool isChecked;

        public event EventHandler CheckedChanged;

        public SwitchCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(40, 22);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) Checked = !Checked;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color track = !Enabled
                ? Color.FromArgb(216, 222, 233)
                : (isChecked ? Ui.Accent : Color.FromArgb(199, 207, 221));
            Rectangle trackRect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Ui.RoundRect(trackRect, Height / 2))
            using (SolidBrush brush = new SolidBrush(track))
                e.Graphics.FillPath(brush, path);
            int knob = Height - 4;
            int left = isChecked ? Width - knob - 2 : 2;
            using (SolidBrush brush = new SolidBrush(Color.White))
                e.Graphics.FillEllipse(brush, left, 2, knob, knob);
        }
    }

    internal sealed class NoticePanel : Panel
    {
        private readonly Label message;
        private readonly bool dashed;
        private readonly Color lineColor;

        public NoticePanel(string glyph, bool warning)
        {
            DoubleBuffered = true;
            dashed = !warning;
            BackColor = warning ? Ui.WarningBg : Ui.Soft;
            lineColor = warning ? Ui.WarningLine : Ui.LineStrong;
            Padding = new Padding(12, 0, 12, 0);

            message = Ui.Label("", 9F, warning ? Ui.Warning : Ui.Muted);
            message.AutoSize = false;
            message.Dock = DockStyle.Fill;
            message.TextAlign = ContentAlignment.MiddleLeft;
            message.AutoEllipsis = true;
            message.Margin = new Padding(0);
            if (string.IsNullOrEmpty(glyph))
            {
                Controls.Add(message);
            }
            else
            {
                Label icon = Ui.Label(glyph, 8.5F, warning ? Ui.Warning : Ui.Muted, FontStyle.Bold);
                icon.AutoSize = false;
                icon.Dock = DockStyle.Left;
                icon.Width = 20;
                icon.TextAlign = ContentAlignment.MiddleLeft;
                Controls.Add(message);
                Controls.Add(icon);
            }
        }

        public string Message
        {
            get { return message.Text; }
            set { message.Text = value; }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            using (GraphicsPath path = Ui.RoundRect(ClientRectangle, 10))
                Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle border = ClientRectangle;
            border.Width -= 1;
            border.Height -= 1;
            using (GraphicsPath path = Ui.RoundRect(border, 10))
            using (Pen pen = new Pen(lineColor))
            {
                if (dashed) pen.DashStyle = DashStyle.Dash;
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    internal static class Ui
    {
        public static readonly Color Canvas = Color.FromArgb(234, 238, 246);
        public static readonly Color Card = Color.White;
        public static readonly Color Soft = Color.FromArgb(247, 249, 253);
        public static readonly Color Line = Color.FromArgb(221, 227, 238);
        public static readonly Color LineStrong = Color.FromArgb(202, 211, 226);
        public static readonly Color Text = Color.FromArgb(23, 32, 51);
        public static readonly Color Muted = Color.FromArgb(108, 119, 139);
        public static readonly Color Subtle = Color.FromArgb(151, 162, 179);
        public static readonly Color Accent = Color.FromArgb(56, 103, 244);
        public static readonly Color AccentDark = Color.FromArgb(42, 79, 207);
        public static readonly Color AccentSoft = Color.FromArgb(236, 241, 255);
        public static readonly Color AccentLine = Color.FromArgb(185, 202, 253);
        public static readonly Color Success = Color.FromArgb(22, 131, 91);
        public static readonly Color Error = Color.FromArgb(190, 52, 64);
        public static readonly Color Warning = Color.FromArgb(138, 90, 10);
        public static readonly Color WarningBg = Color.FromArgb(255, 248, 232);
        public static readonly Color WarningLine = Color.FromArgb(240, 212, 154);

        public static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            if (bounds.Width < diameter || bounds.Height < diameter)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Font Font(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
        }

        public static Label Label(string text, float size, Color color,
            FontStyle style = FontStyle.Regular)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = color,
                Font = Font(size, style),
                BackColor = Color.Transparent
            };
        }
    }
    internal sealed class MainForm : Form
    {
        private static readonly Size[] Presets43 =
        {
            new Size(1920, 1440), new Size(1600, 1200), new Size(1280, 960)
        };
        private static readonly Size[] Presets169 =
        {
            new Size(1920, 1080), new Size(1600, 900), new Size(1280, 720)
        };

        private readonly ListBox windowList = new ListBox();
        private readonly PillLabel countLabel = new PillLabel("0 个窗口", 8.5F, Ui.Muted, Ui.Soft, Ui.Line);
        private readonly PillLabel currentSizeLabel = new PillLabel("未选择", 8.5F, Ui.Muted, Ui.Soft, Ui.Line);
        private readonly TextBox widthInput = MakeSizeInput("1280");
        private readonly TextBox heightInput = MakeSizeInput("720");
        private readonly SwitchCheck centerCheck = new SwitchCheck();
        private readonly Label centerHelp = Ui.Label("", 9F, Ui.Muted);
        private readonly Button updateButton = LinkButton("⟳ 检查更新");
        private bool checkingUpdate;
        private readonly Button applyButton = new Button();
        private readonly Button centerButton = new Button();
        private readonly Label statusText = Ui.Label("请选择一个窗口开始", 9F, Ui.Muted);
        private readonly Label statusDot = Ui.Label("●", 9F, Ui.Success);
        private readonly NoticePanel warningPanel = new NoticePanel("△", true);
        private readonly NoticePanel hintPanel = new NoticePanel("", false);
        private readonly List<Button> presetButtons = new List<Button>();
        private RowStyle warningRowStyle;
        private IntPtr selectedHandle;
        private bool updatingInputs;
        private readonly Font itemFont = Ui.Font(9.5F);
        private readonly Font titleFont = Ui.Font(9.8F, FontStyle.Bold);
        private readonly Font iconFont = Ui.Font(9F, FontStyle.Bold);
        private readonly Font subtitleFont = Ui.Font(8.5F);

        internal MainForm()
        {
            Text = "窗口分辨率助手";
            ClientSize = new Size(1040, 664);
            MinimumSize = new Size(920, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Canvas;
            Font = Ui.Font(9.5F);
            AutoScaleMode = AutoScaleMode.Dpi;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Ui.Canvas;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            Controls.Add(root);

            root.Controls.Add(BuildAppBar(), 0, 0);
            root.Controls.Add(BuildBody(), 0, 1);
            root.Controls.Add(BuildFooter(), 0, 2);

            centerCheck.CheckedChanged += delegate { UpdateState(); };
            widthInput.TextChanged += delegate { UpdateState(); };
            heightInput.TextChanged += delegate { UpdateState(); };
            windowList.SelectedIndexChanged += delegate { OnSelectionChanged(); };
            windowList.DoubleClick += delegate { CenterOnly(); };
            applyButton.Click += delegate { ApplyResolution(); };
            centerButton.Click += delegate { CenterOnly(); };
            Shown += delegate { RefreshWindows(true); };
            FormClosing += delegate { checkingUpdate = false; };
            AcceptButton = applyButton;
            SetSelected(false);
        }

        private static TextBox MakeSizeInput(string text)
        {
            TextBox input = new TextBox();
            input.MaxLength = 5;
            input.Text = text;
            input.BorderStyle = BorderStyle.None;
            input.TextAlign = HorizontalAlignment.Right;
            input.Font = Ui.Font(17F, FontStyle.Bold);
            input.ForeColor = Ui.Text;
            input.BackColor = Color.White;
            input.Margin = new Padding(0);
            return input;
        }

        private static void FitPill(PillLabel pill, string text)
        {
            pill.Text = text;
            pill.Size = new Size(TextRenderer.MeasureText(text, pill.Font).Width + 20, 22);
        }

        private Control BuildAppBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Fill;
            bar.BackColor = Ui.Card;
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Ui.Line))
                    e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
            };

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.Padding = new Padding(18, 0, 18, 0);
            layout.ColumnCount = 6;
            layout.RowCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 41));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            PictureBox icon = new PictureBox();
            icon.Size = new Size(30, 30);
            icon.SizeMode = PictureBoxSizeMode.Zoom;
            icon.Anchor = AnchorStyles.Left;
            icon.Margin = new Padding(0, 0, 11, 0);
            try
            {
                using (Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    if (appIcon != null) icon.Image = appIcon.ToBitmap();
            }
            catch { }

            Label title = Ui.Label("窗口分辨率助手", 14.5F, Ui.Text, FontStyle.Bold);
            title.Anchor = AnchorStyles.Left;
            title.Margin = new Padding(0, 0, 10, 0);

            PillLabel version = new PillLabel("v" + UpdateCheck.CurrentVersion, 8.5F, Ui.Muted, Ui.Soft, Ui.Line);
            version.Size = new Size(56, 22);
            version.Anchor = AnchorStyles.Left;

            updateButton.Anchor = AnchorStyles.Right;
            updateButton.Margin = new Padding(0, 0, 8, 0);
            updateButton.Click += delegate { CheckForUpdate(); };

            Button refresh = LinkButton("↻ 刷新列表");
            refresh.Anchor = AnchorStyles.Right;
            refresh.Margin = new Padding(0);
            refresh.Click += delegate { RefreshWindows(true); };

            layout.Controls.Add(icon, 0, 0);
            layout.Controls.Add(title, 1, 0);
            layout.Controls.Add(version, 2, 0);
            layout.Controls.Add(updateButton, 4, 0);
            layout.Controls.Add(refresh, 5, 0);
            bar.Controls.Add(layout);
            return bar;
        }

        private Control BuildBody()
        {
            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Color.Transparent;
            body.Padding = new Padding(16, 14, 16, 14);
            body.ColumnCount = 2;
            body.RowCount = 1;
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 414));
            body.Controls.Add(BuildWindowCard(), 0, 0);
            body.Controls.Add(BuildSettingsCard(), 1, 0);
            return body;
        }

        private static Control BuildCardHead(string titleText, PillLabel pill)
        {
            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Color.Transparent;
            header.Margin = new Padding(0);
            header.Padding = new Padding(14, 0, 14, 0);
            header.ColumnCount = 3;
            header.RowCount = 1;
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Ui.Line))
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            Label title = Ui.Label(titleText, 10.5F, Ui.Text, FontStyle.Bold);
            title.Anchor = AnchorStyles.Left;
            title.Margin = new Padding(0);
            pill.Anchor = AnchorStyles.Right;
            pill.Margin = new Padding(0);
            header.Controls.Add(title, 0, 0);
            header.Controls.Add(pill, 2, 0);
            return header;
        }

        private Control BuildWindowCard()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 7, 0);

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.BackColor = Color.Transparent;
            shell.ColumnCount = 1;
            shell.RowCount = 3;
            shell.Padding = new Padding(1, 0, 1, 1);
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            windowList.Dock = DockStyle.Fill;
            windowList.BorderStyle = BorderStyle.None;
            windowList.BackColor = Ui.Card;
            windowList.ForeColor = Ui.Text;
            windowList.Font = itemFont;
            windowList.DrawMode = DrawMode.OwnerDrawFixed;
            windowList.ItemHeight = 54;
            windowList.IntegralHeight = false;
            windowList.Margin = new Padding(0);
            windowList.Padding = new Padding(7, 2, 7, 2);
            windowList.Cursor = Cursors.Hand;
            windowList.DrawItem += DrawWindowItem;

            Panel noteRow = new Panel();
            noteRow.Dock = DockStyle.Fill;
            noteRow.BackColor = Ui.Card;
            noteRow.Margin = new Padding(0);
            noteRow.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Ui.Line))
                    e.Graphics.DrawLine(pen, 0, 0, noteRow.Width, 0);
            };
            Label note = Ui.Label("仅显示当前可见且有标题的普通窗口", 8.5F, Ui.Subtle);
            note.AutoSize = false;
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.Padding = new Padding(14, 0, 8, 0);
            noteRow.Controls.Add(note);

            shell.Controls.Add(BuildCardHead("窗口", countLabel), 0, 0);
            shell.Controls.Add(windowList, 0, 1);
            shell.Controls.Add(noteRow, 0, 2);
            card.Controls.Add(shell);
            return card;
        }
        private Control BuildSettingsCard()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(7, 0, 0, 0);

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.BackColor = Color.Transparent;
            shell.ColumnCount = 1;
            shell.RowCount = 2;
            shell.Padding = new Padding(1, 0, 1, 1);
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            TableLayoutPanel form = new TableLayoutPanel();
            form.Dock = DockStyle.Fill;
            form.BackColor = Color.Transparent;
            form.Margin = new Padding(0);
            form.Padding = new Padding(14, 14, 14, 14);
            form.ColumnCount = 1;
            form.RowCount = 8;
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            warningRowStyle = new RowStyle(SizeType.Absolute, 0);
            form.RowStyles.Add(warningRowStyle);
            form.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            form.Controls.Add(BuildSizeInputs(), 0, 0);
            form.Controls.Add(BuildPresetHead(), 0, 1);
            form.Controls.Add(BuildPresetRow("16:9", Presets169), 0, 2);
            form.Controls.Add(BuildPresetRow("4:3", Presets43), 0, 3);
            form.Controls.Add(BuildDivider(), 0, 4);
            form.Controls.Add(BuildCenterOption(), 0, 5);

            warningPanel.Dock = DockStyle.Fill;
            warningPanel.Margin = new Padding(0, 10, 0, 0);
            warningPanel.Visible = false;
            form.Controls.Add(warningPanel, 0, 6);

            hintPanel.Dock = DockStyle.Top;
            hintPanel.Height = 36;
            hintPanel.Margin = new Padding(0, 10, 0, 0);
            hintPanel.Message = "先在左侧选择一个窗口，再设置尺寸。";
            hintPanel.Visible = false;
            form.Controls.Add(hintPanel, 0, 7);

            shell.Controls.Add(BuildCardHead("目标尺寸", currentSizeLabel), 0, 0);
            shell.Controls.Add(form, 0, 1);
            card.Controls.Add(shell);
            return card;
        }

        private Control BuildSizeInputs()
        {
            TableLayoutPanel row = new TableLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.BackColor = Color.Transparent;
            row.Margin = new Padding(0);
            row.ColumnCount = 3;
            row.RowCount = 1;
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            row.Controls.Add(new FieldPanel("宽度", "px", widthInput), 0, 0);
            Label times = Ui.Label("×", 11F, Ui.Subtle);
            times.Anchor = AnchorStyles.None;
            times.Margin = new Padding(0);
            row.Controls.Add(times, 1, 0);
            row.Controls.Add(new FieldPanel("高度", "px", heightInput), 2, 0);
            return row;
        }

        private static Control BuildPresetHead()
        {
            TableLayoutPanel head = new TableLayoutPanel();
            head.Dock = DockStyle.Fill;
            head.BackColor = Color.Transparent;
            head.Margin = new Padding(0);
            head.ColumnCount = 2;
            head.RowCount = 1;
            head.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Label title = Ui.Label("快捷预设", 9.8F, Ui.Text, FontStyle.Bold);
            title.Anchor = AnchorStyles.Left;
            title.Margin = new Padding(0, 0, 8, 0);
            Label help = Ui.Label("只填入输入框，不立即应用", 8.5F, Ui.Subtle);
            help.Anchor = AnchorStyles.Left;
            help.Margin = new Padding(0);
            head.Controls.Add(title, 0, 0);
            head.Controls.Add(help, 1, 0);
            return head;
        }

        private Control BuildPresetRow(string caption, Size[] sizes)
        {
            TableLayoutPanel row = new TableLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.BackColor = Color.Transparent;
            row.Margin = new Padding(0);
            row.ColumnCount = 4;
            row.RowCount = 1;
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

            Label label = Ui.Label(caption, 8.8F, Ui.Muted);
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(0);
            row.Controls.Add(label, 0, 0);
            for (int i = 0; i < sizes.Length; i++)
            {
                Button chip = MakeChip(sizes[i]);
                presetButtons.Add(chip);
                row.Controls.Add(chip, i + 1, 0);
            }
            return row;
        }

        private Button MakeChip(Size size)
        {
            Button chip = new Button();
            chip.Text = size.Width + "×" + size.Height;
            chip.Tag = size;
            chip.Dock = DockStyle.Fill;
            chip.Margin = new Padding(4, 0, 0, 0);
            chip.FlatStyle = FlatStyle.Flat;
            chip.FlatAppearance.BorderSize = 1;
            chip.FlatAppearance.BorderColor = Ui.Line;
            chip.FlatAppearance.MouseOverBackColor = Color.FromArgb(239, 243, 249);
            chip.BackColor = Ui.Soft;
            chip.ForeColor = Color.FromArgb(75, 86, 109);
            chip.Font = Ui.Font(8.8F);
            chip.Cursor = Cursors.Hand;
            chip.Resize += delegate { chip.Region = new Region(Ui.RoundRect(chip.ClientRectangle, 8)); };
            chip.Click += delegate
            {
                updatingInputs = true;
                widthInput.Text = size.Width.ToString();
                heightInput.Text = size.Height.ToString();
                updatingInputs = false;
                SetStatus("已填入 " + size.Width + " × " + size.Height + "，点击应用生效", false);
                UpdateState();
            };
            return chip;
        }

        private static Control BuildDivider()
        {
            Panel divider = new Panel();
            divider.Dock = DockStyle.Bottom;
            divider.Height = 1;
            divider.BackColor = Ui.Line;
            divider.Margin = new Padding(0, 14, 0, 14);
            return divider;
        }

        private Control BuildCenterOption()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.Margin = new Padding(0);
            layout.ColumnCount = 2;
            layout.RowCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            centerCheck.Anchor = AnchorStyles.Left;
            centerCheck.Margin = new Padding(0);
            layout.Controls.Add(centerCheck, 0, 0);

            TableLayoutPanel text = new TableLayoutPanel();
            text.Dock = DockStyle.Fill;
            text.BackColor = Color.Transparent;
            text.Margin = new Padding(0);
            text.ColumnCount = 1;
            text.RowCount = 2;
            text.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
            text.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label title = Ui.Label("应用后居中到当前屏幕", 9.8F, Ui.Text, FontStyle.Bold);
            title.Anchor = AnchorStyles.Left;
            title.Margin = new Padding(0);
            title.Cursor = Cursors.Hand;
            title.Click += delegate
            {
                if (centerCheck.Enabled) centerCheck.Checked = !centerCheck.Checked;
            };

            centerHelp.AutoSize = false;
            centerHelp.Dock = DockStyle.Fill;
            centerHelp.TextAlign = ContentAlignment.MiddleLeft;
            centerHelp.Margin = new Padding(0);
            centerHelp.Cursor = Cursors.Hand;
            centerHelp.Click += delegate
            {
                if (centerCheck.Enabled) centerCheck.Checked = !centerCheck.Checked;
            };

            text.Controls.Add(title, 0, 0);
            text.Controls.Add(centerHelp, 0, 1);
            layout.Controls.Add(text, 1, 0);
            return layout;
        }
        private Control BuildFooter()
        {
            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Color.FromArgb(251, 252, 255);
            footer.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Ui.Line))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.Padding = new Padding(18, 0, 18, 0);
            layout.ColumnCount = 2;
            layout.RowCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 304));
            footer.Controls.Add(layout);

            FlowLayoutPanel status = new FlowLayoutPanel();
            status.Dock = DockStyle.Fill;
            status.BackColor = Color.Transparent;
            status.FlowDirection = FlowDirection.LeftToRight;
            status.WrapContents = false;
            status.Margin = new Padding(0);
            status.Padding = new Padding(0, 21, 0, 0);
            statusDot.Margin = new Padding(0, 3, 7, 0);
            status.Controls.Add(statusDot);
            statusText.AutoSize = false;
            statusText.Height = 22;
            statusText.Width = 470;
            statusText.TextAlign = ContentAlignment.MiddleLeft;
            statusText.AutoEllipsis = true;
            status.Controls.Add(statusText);
            layout.Controls.Add(status, 0, 0);

            TableLayoutPanel actions = new TableLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.BackColor = Color.Transparent;
            actions.ColumnCount = 3;
            actions.RowCount = 1;
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            actions.Margin = new Padding(0);
            actions.Padding = new Padding(0, 13, 0, 0);
            centerButton.Text = "仅居中";
            StyleButton(centerButton, false);
            applyButton.Text = "应用分辨率";
            StyleButton(applyButton, true);
            centerButton.Dock = DockStyle.Fill;
            applyButton.Dock = DockStyle.Fill;
            centerButton.Margin = new Padding(0);
            applyButton.Margin = new Padding(0);
            actions.Controls.Add(centerButton, 0, 0);
            actions.Controls.Add(applyButton, 2, 0);
            layout.Controls.Add(actions, 1, 0);
            return footer;
        }

        private static Button LinkButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.AutoSize = false;
            button.Size = new Size(104, 30);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Ui.LineStrong;
            button.FlatAppearance.MouseOverBackColor = Ui.Soft;
            button.BackColor = Color.White;
            button.ForeColor = Ui.Text;
            button.Font = Ui.Font(8.8F);
            button.Cursor = Cursors.Hand;
            button.Resize += delegate { button.Region = new Region(Ui.RoundRect(button.ClientRectangle, 8)); };
            return button;
        }

        private static void StyleButton(Button button, bool primary)
        {
            button.AutoSize = false;
            button.Height = 38;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.Font = Ui.Font(9.5F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            if (primary)
            {
                button.BackColor = Ui.Accent;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderColor = Ui.Accent;
                button.FlatAppearance.MouseOverBackColor = Ui.AccentDark;
                button.FlatAppearance.MouseDownBackColor = Ui.AccentDark;
            }
            else
            {
                button.BackColor = Color.White;
                button.ForeColor = Ui.Text;
                button.FlatAppearance.BorderColor = Ui.LineStrong;
                button.FlatAppearance.MouseOverBackColor = Ui.Soft;
            }
            button.Resize += delegate { button.Region = new Region(Ui.RoundRect(button.ClientRectangle, 9)); };
        }

        private void DrawWindowItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= windowList.Items.Count) return;
            WindowItem item = windowList.Items[e.Index] as WindowItem;
            if (item == null) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle row = e.Bounds;
            row.Inflate(-3, -2);
            using (GraphicsPath rowPath = Ui.RoundRect(row, 10))
            using (SolidBrush rowBrush = new SolidBrush(selected ? Ui.AccentSoft : Ui.Card))
            {
                e.Graphics.FillPath(rowBrush, rowPath);
                if (selected)
                    using (Pen rowPen = new Pen(Ui.AccentLine))
                        e.Graphics.DrawPath(rowPen, rowPath);
            }
            if (selected)
            {
                using (SolidBrush accent = new SolidBrush(Ui.Accent))
                    e.Graphics.FillRectangle(accent, row.Left, row.Top + 14, 3, row.Height - 28);
            }

            Rectangle iconRect = new Rectangle(row.Left + 12, row.Top + (row.Height - 32) / 2, 32, 32);
            using (GraphicsPath path = Ui.RoundRect(iconRect, 9))
            using (SolidBrush fill = new SolidBrush(selected ? Color.FromArgb(217, 227, 255) : Color.FromArgb(242, 245, 250)))
                e.Graphics.FillPath(fill, path);
            string letter = item.Title.Substring(0, 1).ToUpperInvariant();
            TextRenderer.DrawText(e.Graphics, letter, iconFont, iconRect,
                selected ? Ui.Accent : Ui.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int tickSpace = 26;
            int pillWidth = TextRenderer.MeasureText(item.SizeText, subtitleFont).Width + 18;
            Rectangle pill = new Rectangle(row.Right - 12 - tickSpace - pillWidth,
                row.Top + (row.Height - 22) / 2, pillWidth, 22);
            using (GraphicsPath path = Ui.RoundRect(pill, 11))
            using (SolidBrush fill = new SolidBrush(selected ? Color.White : Ui.Soft))
            using (Pen pen = new Pen(selected ? Ui.AccentLine : Ui.Line))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, item.SizeText, subtitleFont, pill,
                selected ? Color.FromArgb(30, 63, 157) : Ui.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int textLeft = iconRect.Right + 12;
            int textWidth = pill.Left - textLeft - 12;
            if (textWidth < 40) textWidth = 40;
            TextRenderer.DrawText(e.Graphics, item.Title, titleFont,
                new Rectangle(textLeft, row.Top + 8, textWidth, 20),
                selected ? Color.FromArgb(30, 63, 157) : Ui.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, item.ProcessName, subtitleFont,
                new Rectangle(textLeft, row.Top + 27, textWidth, 18), Ui.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (selected)
            {
                Rectangle check = new Rectangle(row.Right - 12 - 18, row.Top + (row.Height - 18) / 2, 18, 18);
                using (SolidBrush brush = new SolidBrush(Ui.Accent))
                    e.Graphics.FillEllipse(brush, check);
                TextRenderer.DrawText(e.Graphics, "✓", Ui.Font(8.5F, FontStyle.Bold), check,
                    Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
        private void RefreshWindows(bool announce)
        {
            IntPtr previous = selectedHandle;
            List<WindowItem> items = Native.EnumerateWindows(Handle);
            windowList.BeginUpdate();
            try
            {
                windowList.Items.Clear();
                foreach (WindowItem item in items) windowList.Items.Add(item);
            }
            finally { windowList.EndUpdate(); }
            FitPill(countLabel, items.Count + " 个窗口");

            int restored = -1;
            for (int i = 0; i < windowList.Items.Count; i++)
            {
                WindowItem item = windowList.Items[i] as WindowItem;
                if (item != null && item.Handle == previous) { restored = i; break; }
            }
            if (restored >= 0) windowList.SelectedIndex = restored;
            else if (windowList.SelectedIndex >= 0) windowList.ClearSelected();
            if (restored < 0 && previous != IntPtr.Zero && announce)
                SetStatus("之前选择的窗口已关闭，已刷新列表", true);
            else if (announce)
                SetStatus("共有 " + items.Count + " 个可调整窗口", false);
            OnSelectionChanged();
        }

        private void OnSelectionChanged()
        {
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null)
            {
                selectedHandle = IntPtr.Zero;
                SetSelected(false);
                FitPill(currentSizeLabel, "未选择");
                SetStatus("请选择一个窗口开始", false);
                return;
            }
            if (!Native.WindowExists(item.Handle) || !Native.IsResponsive(item.Handle))
            {
                RefreshWindows(true);
                return;
            }
            selectedHandle = item.Handle;
            Rectangle bounds = Native.WindowBounds(item.Handle);
            FitPill(currentSizeLabel, "当前 " + bounds.Width + " × " + bounds.Height);
            updatingInputs = true;
            widthInput.Text = Math.Max(1, Math.Min(10000, bounds.Width)).ToString();
            heightInput.Text = Math.Max(1, Math.Min(10000, bounds.Height)).ToString();
            updatingInputs = false;
            SetSelected(true);
            SetStatus("已选择 " + item.Title + " · 当前 " + bounds.Width + " × " + bounds.Height, false);
            UpdateState();
        }

        private void SetSelected(bool selected)
        {
            widthInput.Enabled = selected;
            heightInput.Enabled = selected;
            centerCheck.Enabled = selected;
            applyButton.Enabled = selected;
            centerButton.Enabled = selected;
            foreach (Button chip in presetButtons) chip.Enabled = selected;
            hintPanel.Visible = !selected;
            if (!selected)
            {
                warningPanel.Visible = false;
                if (warningRowStyle != null) warningRowStyle.Height = 0;
                applyButton.Text = "应用分辨率";
                centerHelp.Text = "选择窗口后，可选择是否居中。";
            }
        }

        private void UpdateState()
        {
            if (updatingInputs) return;
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null || selectedHandle == IntPtr.Zero)
            {
                SetSelected(false);
                return;
            }
            int width;
            int height;
            if (!TryReadDimensions(out width, out height))
            {
                warningPanel.Visible = false;
                if (warningRowStyle != null) warningRowStyle.Height = 0;
                applyButton.Enabled = false;
                applyButton.Text = "应用分辨率";
                return;
            }
            Rectangle area = Native.WorkArea(selectedHandle);
            bool excessive = Geometry.ExceedsWorkArea(area, width, height);
            warningPanel.Visible = excessive;
            if (warningRowStyle != null) warningRowStyle.Height = excessive ? 46 : 0;
            if (excessive)
                warningPanel.Message = "大于当前屏幕工作区（" + area.Width + " × " + area.Height +
                    "），可能覆盖任务栏。";
            centerHelp.Text = centerCheck.Checked
                ? "调整尺寸后，把窗口放到当前屏幕中央。"
                : "保持窗口当前位置；需要居中时再打开。";
            applyButton.Enabled = true;
            applyButton.Text = "应用 " + width + " × " + height + (centerCheck.Checked ? " 并居中" : "");
            foreach (Button chip in presetButtons)
            {
                Size preset = (Size)chip.Tag;
                bool active = preset.Width == width && preset.Height == height;
                chip.BackColor = active ? Ui.AccentSoft : Ui.Soft;
                chip.ForeColor = active ? Color.FromArgb(36, 75, 185) : Color.FromArgb(75, 86, 109);
                chip.FlatAppearance.BorderColor = active ? Ui.AccentLine : Ui.Line;
            }
        }

        private bool TryReadDimensions(out int width, out int height)
        {
            width = 0;
            height = 0;
            return int.TryParse(widthInput.Text, out width) &&
                int.TryParse(heightInput.Text, out height) &&
                width >= 1 && width <= 10000 &&
                height >= 1 && height <= 10000;
        }

        private void ApplyResolution()
        {
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null || !Native.WindowExists(item.Handle) ||
                !Native.IsResponsive(item.Handle))
            {
                RefreshWindows(true);
                SetStatus("所选窗口已关闭或无响应，请重新选择", true);
                return;
            }
            int width;
            int height;
            if (!TryReadDimensions(out width, out height))
            {
                SetStatus("宽度和高度必须是 1–10000 之间的整数", true);
                return;
            }
            Rectangle bounds = Native.WindowBounds(item.Handle);
            Rectangle area = Native.WorkArea(item.Handle);
            Rectangle target = Geometry.TargetRect(area, bounds, width, height, centerCheck.Checked);
            if (!Native.Move(item.Handle, target))
            {
                SetStatus(Native.LastMoveError == 5 ? "权限不足：请以管理员身份运行后再调整" : "调整失败，窗口可能已关闭", true);
                return;
            }
            FitPill(currentSizeLabel, "当前 " + width + " × " + height);
            SetStatus("已将 " + item.Title + " 调整为 " + width + " × " + height +
                (centerCheck.Checked ? "，并居中" : ""), false);
        }

        private void CenterOnly()
        {
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null) return;
            if (!Native.WindowExists(item.Handle) || !Native.IsResponsive(item.Handle))
            {
                RefreshWindows(true);
                SetStatus("所选窗口已关闭或无响应，请重新选择", true);
                return;
            }
            Rectangle bounds = Native.WindowBounds(item.Handle);
            Rectangle area = Native.WorkArea(item.Handle);
            Rectangle target = Geometry.CenterIn(area, bounds);
            if (!Native.Move(item.Handle, target))
            {
                SetStatus(Native.LastMoveError == 5 ? "权限不足：请以管理员身份运行后再调整" : "居中失败，窗口可能已关闭", true);
                return;
            }
            SetStatus("已将 " + item.Title + " 居中，尺寸保持不变", false);
        }

        private void CheckForUpdate()
        {
            if (checkingUpdate) return;
            checkingUpdate = true;
            updateButton.Enabled = false;
            updateButton.Text = "\u68c0\u67e5\u4e2d\u2026";
            SetStatus("\u6b63\u5728\u68c0\u67e5\u66f4\u65b0\u2026", false);

            Thread worker = new Thread(delegate()
            {
                string json = null;
                string error = null;
                try
                {
                    json = UpdateService.FetchLatest();
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke(new Action(delegate { OnUpdateChecked(json, error); }));
                }
                catch (InvalidOperationException) { }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void OnUpdateChecked(string json, string error)
        {
            checkingUpdate = false;
            updateButton.Enabled = true;
            updateButton.Text = "\u27f3 \u68c0\u67e5\u66f4\u65b0";
            if (!string.IsNullOrEmpty(error))
            {
                SetStatus("\u68c0\u67e5\u66f4\u65b0\u5931\u8d25\uff1a" + error, true);
                return;
            }
            string tag = UpdateService.ReadTag(json);
            if (string.IsNullOrEmpty(tag))
            {
                SetStatus("\u68c0\u67e5\u66f4\u65b0\u5931\u8d25\uff1a\u8fd4\u56de\u5185\u5bb9\u65e0\u6cd5\u89e3\u6790", true);
                return;
            }
            if (UpdateCheck.Compare(UpdateCheck.CurrentVersion, tag) >= 0)
            {
                SetStatus("\u5f53\u524d\u5df2\u662f\u6700\u65b0\u7248\u672c v" + UpdateCheck.CurrentVersion, false);
                return;
            }
            string name = UpdateService.ReadName(json);
            string notes = UpdateService.ReadBody(json);
            SetStatus("\u53d1\u73b0\u65b0\u7248\u672c " + tag, false);
            ShowUpdateDialog(tag, name, notes);
        }

        private void ShowUpdateDialog(string tag, string name, string notes)
        {
            string title = "\u53d1\u73b0\u65b0\u7248\u672c " + tag;
            string head = "\u5f53\u524d\u7248\u672c v" + UpdateCheck.CurrentVersion +
                "\uff0c\u6700\u65b0\u7248\u672c " + tag + "\u3002";
            if (!string.IsNullOrEmpty(name)) head += "\r\n" + name;
            string body = string.IsNullOrEmpty(notes) ? "\r\n" : "\r\n\r\n" + notes.Trim();
            DialogResult result = MessageBox.Show(this, head + body,
                title, MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
            if (result == DialogResult.OK) OpenReleasesPage();
        }

        private static void OpenReleasesPage()
        {
            try
            {
                Process.Start(new ProcessStartInfo(UpdateCheck.ReleasesPageUrl)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("\u65e0\u6cd5\u6253\u5f00\u4e0b\u8f7d\u9875\uff1a" + ex.Message,
                    "\u68c0\u67e5\u66f4\u65b0", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SetStatus(string text, bool error)
        {
            statusText.Text = text;
            statusText.ForeColor = error ? Ui.Error : Ui.Muted;
            statusDot.ForeColor = error ? Ui.Error : Ui.Success;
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