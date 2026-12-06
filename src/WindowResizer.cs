using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private readonly Label countLabel = Ui.Label("0 个窗口", 8.5F, Ui.Muted);
        private readonly Label currentSizeLabel = Ui.Label("未选择", 8.5F, Ui.Muted);
        private readonly TextBox widthInput = MakeSizeInput();
        private readonly TextBox heightInput = MakeSizeInput();
        private readonly CheckBox centerCheck = new CheckBox();
        private readonly Label centerHelp = Ui.Label("", 8.5F, Ui.Muted);
        private readonly Button applyButton = new Button();
        private readonly Button centerButton = new Button();
        private readonly Label statusText = Ui.Label("请选择一个窗口开始", 9F, Ui.Muted);
        private readonly Label statusDot = Ui.Label("●", 9F, Ui.Success);
        private readonly Panel warningPanel = new Panel();
        private readonly Label warningText = Ui.Label("", 8.5F, Ui.Warning);
        private readonly List<Button> presetButtons = new List<Button>();
        private TableLayoutPanel rightLayout;
        private RowStyle warningRowStyle;
        private IntPtr selectedHandle;
        private bool updatingInputs;
        private readonly Font itemFont = Ui.Font(9.5F);
        private readonly Font iconFont = Ui.Font(7.5F, FontStyle.Bold);

        internal MainForm()
        {
            Text = "窗口分辨率";
            ClientSize = new Size(840, 640);
            MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Canvas;
            Font = Ui.Font(9F);
            AutoScaleMode = AutoScaleMode.Dpi;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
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
            AcceptButton = applyButton;
            SetSelected(false);
        }

        private static TextBox MakeSizeInput()
        {
            TextBox input = new TextBox();
            input.MaxLength = 5;
            input.Multiline = true;
            input.AcceptsReturn = false;
            input.Text = "1280";
            input.BorderStyle = BorderStyle.FixedSingle;
            input.TextAlign = HorizontalAlignment.Center;
            input.Font = Ui.Font(10F, FontStyle.Bold);
            input.ForeColor = Ui.Text;
            input.BackColor = Color.White;
            input.Margin = new Padding(0);
            input.Dock = DockStyle.Fill;
            return input;
        }
        private Control BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.Padding = new Padding(26, 18, 26, 10);
            header.BackColor = Ui.Canvas;

            PictureBox icon = new PictureBox();
            icon.Location = new Point(26, 28);
            icon.Size = new Size(38, 38);
            icon.SizeMode = PictureBoxSizeMode.Zoom;
            try
            {
                using (Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    if (appIcon != null) icon.Image = appIcon.ToBitmap();
            }
            catch { }
            header.Controls.Add(icon);

            Label title = Ui.Label("窗口分辨率", 16F, Ui.Text, FontStyle.Bold);
            title.Location = new Point(78, 21);
            header.Controls.Add(title);
            Label subtitle = Ui.Label("先选择窗口，再设置目标尺寸。需要时，勾选居中。", 9F, Ui.Muted);
            subtitle.Location = new Point(80, 51);
            header.Controls.Add(subtitle);
            return header;
        }
        private Control BuildBody()
        {
            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(22, 0, 22, 0);
            body.ColumnCount = 2;
            body.RowCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            body.Controls.Add(BuildWindowCard(), 0, 0);
            body.Controls.Add(BuildSettingsCard(), 1, 0);
            return body;
        }

        private Control BuildWindowCard()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 0);

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 3;
            shell.Padding = new Padding(1, 0, 1, 1);
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.Padding = new Padding(13, 0, 10, 0);
            header.ColumnCount = 5;
            header.RowCount = 1;
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 33));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.Controls.Add(StepBadge("1"), 0, 0);
            Label title = Ui.Label("选择窗口", 9.5F, Ui.Text, FontStyle.Bold);
            title.Anchor = AnchorStyles.Left;
            header.Controls.Add(title, 1, 0);
            countLabel.Anchor = AnchorStyles.Right;
            countLabel.Margin = new Padding(6, 0, 6, 0);
            header.Controls.Add(countLabel, 3, 0);
            Button refresh = LinkButton("刷新");
            refresh.Click += delegate { RefreshWindows(true); };
            header.Controls.Add(refresh, 4, 0);

            Label note = Ui.Label("只显示当前可见且有标题的普通窗口", 8F, Ui.Subtle);
            note.Dock = DockStyle.Fill;
            note.Padding = new Padding(13, 4, 8, 0);

            windowList.Dock = DockStyle.Fill;
            windowList.BorderStyle = BorderStyle.None;
            windowList.BackColor = Ui.Card;
            windowList.ForeColor = Ui.Text;
            windowList.Font = itemFont;
            windowList.DrawMode = DrawMode.OwnerDrawFixed;
            windowList.ItemHeight = 44;
            windowList.IntegralHeight = false;
            windowList.Margin = new Padding(0);
            windowList.Padding = new Padding(7, 2, 7, 2);
            windowList.DrawItem += DrawWindowItem;

            shell.Controls.Add(header, 0, 0);
            shell.Controls.Add(windowList, 0, 1);
            shell.Controls.Add(note, 0, 2);
            card.Controls.Add(shell);
            return card;
        }
        private Control BuildSettingsCard()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(8, 0, 0, 0);

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 2;
            shell.Padding = new Padding(1, 0, 1, 1);
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.Padding = new Padding(13, 0, 10, 0);
            header.ColumnCount = 4;
            header.RowCount = 1;
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 33));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.Controls.Add(StepBadge("2"), 0, 0);
            Label title = Ui.Label("设置目标尺寸", 9.5F, Ui.Text, FontStyle.Bold);
            title.Anchor = AnchorStyles.Left;
            header.Controls.Add(title, 1, 0);
            currentSizeLabel.Anchor = AnchorStyles.Right;
            header.Controls.Add(currentSizeLabel, 3, 0);

            rightLayout = new TableLayoutPanel();
            rightLayout.Dock = DockStyle.Fill;
            rightLayout.Padding = new Padding(16, 12, 16, 12);
            rightLayout.ColumnCount = 1;
            rightLayout.RowCount = 6;
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            warningRowStyle = new RowStyle(SizeType.Absolute, 0);
            rightLayout.RowStyles.Add(warningRowStyle);
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 101));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 13));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rightLayout.Controls.Add(BuildSizeInputs(), 0, 0);
            rightLayout.Controls.Add(BuildWarning(), 0, 1);
            rightLayout.Controls.Add(BuildPresets(), 0, 2);
            rightLayout.Controls.Add(BuildDivider(), 0, 3);
            rightLayout.Controls.Add(BuildCenterOption(), 0, 4);

            shell.Controls.Add(header, 0, 0);
            shell.Controls.Add(rightLayout, 0, 1);
            card.Controls.Add(shell);
            return card;
        }
        private Control BuildSizeInputs()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.RowCount = 2;
            layout.ColumnCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Label title = Ui.Label("宽 × 高", 9F, Ui.Text, FontStyle.Bold);
            title.Anchor = AnchorStyles.Left;
            layout.Controls.Add(title, 0, 0);

            TableLayoutPanel row = new TableLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.ColumnCount = 3;
            row.RowCount = 1;
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 24));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            row.Controls.Add(MakeField("宽度", widthInput), 0, 0);
            Label times = Ui.Label("×", 11F, Ui.Muted);
            times.Anchor = AnchorStyles.None;
            row.Controls.Add(times, 1, 0);
            row.Controls.Add(MakeField("高度", heightInput), 2, 0);
            layout.Controls.Add(row, 0, 1);
            return layout;
        }

        private static Control MakeField(string caption, TextBox input)
        {
            TableLayoutPanel field = new TableLayoutPanel();
            field.Dock = DockStyle.Fill;
            field.RowCount = 2;
            field.ColumnCount = 1;
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            Label label = Ui.Label(caption, 8F, Ui.Muted);
            label.AutoSize = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Padding = new Padding(8, 0, 0, 0);
            field.Controls.Add(label, 0, 0);
            field.Controls.Add(input, 0, 1);
            return field;
        }

        private Control BuildWarning()
        {
            warningPanel.Dock = DockStyle.Fill;
            warningPanel.BackColor = Ui.WarningBg;
            warningPanel.Padding = new Padding(9, 5, 9, 5);
            warningPanel.Margin = new Padding(0, 5, 0, 4);
            warningPanel.Visible = false;
            Label icon = Ui.Label("△", 8.5F, Ui.Warning, FontStyle.Bold);
            icon.Dock = DockStyle.Left;
            icon.Width = 18;
            icon.TextAlign = ContentAlignment.MiddleLeft;
            warningText.Dock = DockStyle.Fill;
            warningText.TextAlign = ContentAlignment.MiddleLeft;
            warningPanel.Controls.Add(warningText);
            warningPanel.Controls.Add(icon);
            return warningPanel;
        }

        private Control BuildPresets()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.RowCount = 2;
            layout.ColumnCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.Controls.Add(BuildPresetRow("4:3", Presets43), 0, 0);
            layout.Controls.Add(BuildPresetRow("16:9", Presets169), 0, 1);
            return layout;
        }

        private Control BuildPresetRow(string caption, Size[] sizes)
        {
            TableLayoutPanel row = new TableLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.ColumnCount = 2;
            row.RowCount = 1;
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Label label = Ui.Label(caption, 8F, Ui.Muted);
            label.Anchor = AnchorStyles.Left;
            row.Controls.Add(label, 0, 0);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.WrapContents = true;
            flow.AutoScroll = false;
            flow.Margin = new Padding(0);
            flow.Padding = new Padding(0, 3, 0, 0);
            foreach (Size size in sizes)
            {
                Button chip = MakeChip(size);
                presetButtons.Add(chip);
                flow.Controls.Add(chip);
            }
            row.Controls.Add(flow, 1, 0);
            return row;
        }

        private Button MakeChip(Size size)
        {
            Button chip = new Button();
            chip.Text = size.Width + "×" + size.Height;
            chip.Tag = size;
            chip.AutoSize = true;
            chip.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            chip.Height = 27;
            chip.MinimumSize = new Size(82, 27);
            chip.Margin = new Padding(0, 0, 6, 4);
            chip.Padding = new Padding(7, 0, 7, 0);
            chip.FlatStyle = FlatStyle.Flat;
            chip.FlatAppearance.BorderSize = 1;
            chip.FlatAppearance.BorderColor = Ui.Line;
            chip.BackColor = Ui.Soft;
            chip.ForeColor = Ui.Muted;
            chip.Font = Ui.Font(7.8F);
            chip.Cursor = Cursors.Hand;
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
            divider.Dock = DockStyle.Fill;
            divider.BackColor = Ui.Line;
            divider.Margin = new Padding(0, 6, 0, 6);
            return divider;
        }

        private Control BuildCenterOption()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.RowCount = 2;
            layout.ColumnCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            centerCheck.Text = "应用后居中到当前屏幕";
            centerCheck.Font = Ui.Font(9.3F, FontStyle.Bold);
            centerCheck.ForeColor = Ui.Text;
            centerCheck.FlatStyle = FlatStyle.Flat;
            centerCheck.AutoSize = true;
            centerCheck.Margin = new Padding(0);
            layout.Controls.Add(centerCheck, 0, 0);
            centerHelp.Dock = DockStyle.Fill;
            centerHelp.Padding = new Padding(2, 2, 0, 0);
            layout.Controls.Add(centerHelp, 0, 1);
            return layout;
        }
        private Control BuildFooter()
        {
            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Color.FromArgb(251, 252, 255);
            footer.Padding = new Padding(22, 0, 22, 0);
            footer.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Ui.Line)) e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.Controls.Add(layout);

            FlowLayoutPanel status = new FlowLayoutPanel();
            status.Dock = DockStyle.Fill;
            status.FlowDirection = FlowDirection.LeftToRight;
            status.WrapContents = false;
            status.Margin = new Padding(0);
            status.Padding = new Padding(0, 20, 0, 0);
            statusDot.Margin = new Padding(0, 2, 7, 0);
            status.Controls.Add(statusDot);
            statusText.AutoSize = false;
            statusText.Height = 22;
            statusText.Width = 470;
            statusText.TextAlign = ContentAlignment.MiddleLeft;
            statusText.AutoEllipsis = true;
            status.Controls.Add(statusText);
            layout.Controls.Add(status, 0, 0);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.Margin = new Padding(0);
            actions.Padding = new Padding(0, 18, 0, 0);
            applyButton.Text = "应用分辨率";
            StyleButton(applyButton, true);
            centerButton.Text = "仅居中";
            StyleButton(centerButton, false);
            actions.Controls.Add(applyButton);
            actions.Controls.Add(centerButton);
            layout.Controls.Add(actions, 1, 0);
            return footer;
        }

        private static Button LinkButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.AutoSize = true;
            button.Height = 28;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.Transparent;
            button.ForeColor = Ui.Accent;
            button.Font = Ui.Font(8.5F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(4, 0, 0, 0);
            return button;
        }

        private static void StyleButton(Button button, bool primary)
        {
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.MinimumSize = new Size(primary ? 140 : 82, 36);
            button.Height = 36;
            button.Padding = new Padding(13, 0, 13, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.Font = Ui.Font(8.7F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(8, 0, 0, 0);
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
        }

        private static Control StepBadge(string text)
        {
            Panel badge = new Panel();
            badge.Size = new Size(23, 23);
            badge.BackColor = Color.Transparent;
            badge.Anchor = AnchorStyles.Left;
            badge.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(238, 242, 250)))
                    e.Graphics.FillEllipse(brush, 0, 0, 22, 22);
                TextRenderer.DrawText(e.Graphics, text, Ui.Font(7.5F, FontStyle.Bold),
                    new Rectangle(0, 0, 23, 23), Ui.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            return badge;
        }

        private void DrawWindowItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= windowList.Items.Count) return;
            WindowItem item = windowList.Items[e.Index] as WindowItem;
            if (item == null) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color background = selected ? Ui.AccentSoft : Ui.Card;
            using (SolidBrush brush = new SolidBrush(background))
                e.Graphics.FillRectangle(brush, e.Bounds);
            if (selected)
            {
                using (SolidBrush accent = new SolidBrush(Ui.Accent))
                    e.Graphics.FillRectangle(accent, e.Bounds.Left + 1, e.Bounds.Top + 10, 3, e.Bounds.Height - 20);
                using (Pen pen = new Pen(Ui.AccentLine))
                    e.Graphics.DrawRectangle(pen, e.Bounds.Left + 1, e.Bounds.Top + 1,
                        e.Bounds.Width - 3, e.Bounds.Height - 3);
            }
            Rectangle iconRect = new Rectangle(e.Bounds.Left + 13, e.Bounds.Top + 10, 24, 24);
            using (GraphicsPath path = Ui.RoundRect(iconRect, 7))
            using (SolidBrush fill = new SolidBrush(selected ? Color.FromArgb(223, 231, 255) : Color.FromArgb(240, 243, 249)))
                e.Graphics.FillPath(fill, path);
            string letter = item.Title.Substring(0, 1).ToUpperInvariant();
            TextRenderer.DrawText(e.Graphics, letter, iconFont, iconRect,
                selected ? Ui.Accent : Ui.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            Rectangle textRect = new Rectangle(iconRect.Right + 9, e.Bounds.Top,
                e.Bounds.Width - 65, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, item.Title, itemFont, textRect,
                selected ? Color.FromArgb(30, 63, 157) : Color.FromArgb(51, 64, 86),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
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
            countLabel.Text = items.Count + " 个窗口";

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
                currentSizeLabel.Text = "未选择";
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
            currentSizeLabel.Text = "当前 " + bounds.Width + " × " + bounds.Height;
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
            if (warningRowStyle != null) warningRowStyle.Height = excessive ? 42 : 0;
            if (excessive)
                warningText.Text = "大于当前屏幕工作区（" + area.Width + " × " + area.Height +
                    "），可能覆盖任务栏。";
            centerHelp.Text = centerCheck.Checked
                ? "调整尺寸后，将窗口放到当前屏幕中央。"
                : "保持窗口当前位置；需要居中时再勾选。";
            applyButton.Enabled = true;
            applyButton.Text = centerCheck.Checked
                ? "应用 " + width + " × " + height + " 并居中"
                : "应用 " + width + " × " + height;
            foreach (Button chip in presetButtons)
            {
                Size preset = (Size)chip.Tag;
                bool active = preset.Width == width && preset.Height == height;
                chip.BackColor = active ? Ui.AccentSoft : Ui.Soft;
                chip.ForeColor = active ? Color.FromArgb(36, 75, 185) : Ui.Muted;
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
                SetStatus("调整失败，窗口可能已关闭", true);
                return;
            }
            currentSizeLabel.Text = "当前 " + width + " × " + height;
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
                SetStatus("居中失败，窗口可能已关闭", true);
                return;
            }
            SetStatus("已将 " + item.Title + " 居中，尺寸保持不变", false);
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