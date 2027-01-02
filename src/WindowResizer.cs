using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Reflection;
using System.Windows.Forms;
using WindowResizer.Application.Ports;
using WindowResizer.Application.Preferences;
using WindowResizer.Application.Updating;
using WindowResizer.Application.WindowAdjustment;
using WindowResizer.Domain;
using WindowResizer.Presentation.Controls;
using FormsApplication = System.Windows.Forms.Application;

[assembly: AssemblyTitle("WindowResizer")]
[assembly: AssemblyDescription("窗口分辨率与居中工具")]
[assembly: AssemblyCompany("lsl1931")]
[assembly: AssemblyProduct("窗口分辨率助手")]

namespace WindowResizer
{
    internal sealed class WindowItem
    {
        private readonly WindowSnapshot snapshot;
        private readonly IWindowIconSource iconSource;
        private Image cachedIcon;
        private bool iconLoaded;

        public WindowItem(WindowSnapshot snapshot, IWindowIconSource iconSource)
        {
            this.snapshot = snapshot;
            this.iconSource = iconSource;
        }

        public IntPtr Handle { get { return snapshot.Handle; } }
        public string Title { get { return snapshot.Title; } }
        public string ProcessName { get { return snapshot.ProcessName; } }
        public string ExecutablePath { get { return snapshot.ExecutablePath; } }
        public int Width { get { return snapshot.Width; } }
        public int Height { get { return snapshot.Height; } }

        public Image IconImage
        {
            get
            {
                if (!iconLoaded)
                {
                    iconLoaded = true;
                    if (iconSource == null) return null;
                    Image img = iconSource.ForFile(ExecutablePath);
                    if (img == null && !string.IsNullOrEmpty(ProcessName))
                        img = iconSource.ForFileName(ProcessName);
                    cachedIcon = img;
                }
                return cachedIcon;
            }
        }

        public string SizeText { get { return Width + "×" + Height; } }
        public override string ToString() { return Title; }
    }
    internal static class Palette
    {
        public static readonly Color Canvas = Color.FromArgb(0xF4, 0xF6, 0xFA);
        public static readonly Color Card = Color.White;
        public static readonly Color Soft = Color.FromArgb(0xF5, 0xF7, 0xFA);
        public static readonly Color SoftHover = Color.FromArgb(0xEE, 0xF2, 0xF7);
        public static readonly Color RowHover = Color.FromArgb(0xF2, 0xF4, 0xF8);
        public static readonly Color DisabledBg = Color.FromArgb(0xEE, 0xF1, 0xF6);
        public static readonly Color DisabledText = Color.FromArgb(0x5F, 0x69, 0x7B);

        public static readonly Color Line = Color.FromArgb(0xD8, 0xDE, 0xE9);
        public static readonly Color LineStrong = Color.FromArgb(0xCF, 0xD6, 0xE2);

        public static readonly Color Text = Color.FromArgb(0x1A, 0x22, 0x33);
        public static readonly Color Secondary = Color.FromArgb(0x53, 0x5D, 0x70);
        public static readonly Color Muted = Color.FromArgb(0x5B, 0x65, 0x77);

        public static readonly Color Accent = Color.FromArgb(0x2B, 0x5C, 0xE6);
        public static readonly Color AccentHover = Color.FromArgb(0x24, 0x50, 0xD6);
        public static readonly Color AccentPressed = Color.FromArgb(0x1D, 0x43, 0xBA);
        public static readonly Color AccentSoft = Color.FromArgb(0xEE, 0xF3, 0xFF);
        public static readonly Color AccentSoftHover = Color.FromArgb(0xE3, 0xEB, 0xFF);
        public static readonly Color AccentBorder = Color.FromArgb(0xB9, 0xCC, 0xFC);
        public static readonly Color FocusRing = Color.FromArgb(0x6E, 0x96, 0xF8);
        public static readonly Color FocusHalo = Color.FromArgb(38, 0x2B, 0x5C, 0xE6);

        public static readonly Color Success = Color.FromArgb(0x14, 0x7A, 0x53);
        public static readonly Color Error = Color.FromArgb(0xC0, 0x35, 0x40);
        public static readonly Color Warning = Color.FromArgb(0x8A, 0x5A, 0x0A);
        public static readonly Color WarningBg = Color.FromArgb(0xFF, 0xF8, 0xE8);
        public static readonly Color WarningLine = Color.FromArgb(0xF0, 0xD4, 0x9A);

        public static readonly Color FooterBg = Color.FromArgb(0xFB, 0xFC, 0xFD);
        public static readonly Color Field = Color.FromArgb(0xF6, 0xF8, 0xFB);
        public static readonly Color FieldLine = Color.FromArgb(0xE4, 0xE9, 0xF0);

        // 预览是界面唯一主焦点：深色测量屏，只用少量蓝色和警告色。
        public static readonly Color PreviewBg = Color.FromArgb(0x0F, 0x1B, 0x2B);
        public static readonly Color PreviewSurface = Color.FromArgb(0x15, 0x24, 0x38);
        public static readonly Color PreviewGrid = Color.FromArgb(0x23, 0x35, 0x4D);
        public static readonly Color PreviewLine = Color.FromArgb(0x3A, 0x4D, 0x69);
        public static readonly Color PreviewText = Color.FromArgb(0xE8, 0xEF, 0xF8);
        public static readonly Color PreviewMuted = Color.FromArgb(0x93, 0xA5, 0xBC);
        public static readonly Color PreviewCurrent = Color.FromArgb(0x8C, 0x9D, 0xB5);
        public static readonly Color PreviewTarget = Color.FromArgb(0x6E, 0xA0, 0xFF);
        public static readonly Color PreviewTargetFill = Color.FromArgb(38, 0x6E, 0xA0, 0xFF);
        public static readonly Color PreviewWarning = Color.FromArgb(0xF0, 0xB4, 0x5A);
        public static readonly Color PreviewWarningFill = Color.FromArgb(40, 0xF0, 0xB4, 0x5A);

        // 仅供自动化测试检查对比度组合，不在绘制中引用。
        internal static Color[][] ContrastPairs()
        {
            return new Color[][]
            {
                new Color[] { Text, Card },
                new Color[] { Text, Canvas },
                new Color[] { Text, Soft },
                new Color[] { Text, AccentSoft },
                new Color[] { Secondary, Card },
                new Color[] { Secondary, Canvas },
                new Color[] { Secondary, Soft },
                new Color[] { Secondary, AccentSoft },
                new Color[] { Secondary, AccentSoftHover },
                new Color[] { Muted, Card },
                new Color[] { Muted, Canvas },
                new Color[] { Muted, Soft },
                new Color[] { Muted, RowHover },
                new Color[] { Muted, FooterBg },
                new Color[] { Muted, AccentSoft },
                new Color[] { Accent, Card },
                new Color[] { Accent, Canvas },
                new Color[] { Accent, Soft },
                new Color[] { Accent, AccentSoft },
                new Color[] { Color.White, Accent },
                new Color[] { Color.White, AccentHover },
                new Color[] { Color.White, AccentPressed },
                new Color[] { DisabledText, DisabledBg },
                new Color[] { Success, Card },
                new Color[] { Success, FooterBg },
                new Color[] { Error, Card },
                new Color[] { Error, FooterBg },
                new Color[] { Error, AccentSoft },
                new Color[] { Warning, WarningBg },
            };
        }

        internal static double ContrastRatio(Color foreground, Color background)
        {
            double l1 = RelativeLuminance(foreground);
            double l2 = RelativeLuminance(background);
            double high = Math.Max(l1, l2);
            double low = Math.Min(l1, l2);
            return (high + 0.05) / (low + 0.05);
        }

        private static double RelativeLuminance(Color color)
        {
            return 0.2126 * Linearize(color.R) + 0.7152 * Linearize(color.G) + 0.0722 * Linearize(color.B);
        }

        private static double Linearize(int channel)
        {
            double c = channel / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        internal static Color Blend(Color from, Color to, float t)
        {
            if (t < 0F) t = 0F;
            if (t > 1F) t = 1F;
            int r = (int)Math.Round(from.R + (to.R - from.R) * t);
            int g = (int)Math.Round(from.G + (to.G - from.G) * t);
            int b = (int)Math.Round(from.B + (to.B - from.B) * t);
            int a = (int)Math.Round(from.A + (to.A - from.A) * t);
            return Color.FromArgb(a, r, g, b);
        }
    }

    internal enum NoticeKind
    {
        Hint,
        Warning,
        Error
    }

    internal sealed class UiSnapshot
    {
        public bool Selected;
        public bool CanApply;
        public bool CenterChecked;
        public bool Oversize;
        public string ApplyText = "应用分辨率";
        public string NoticeText = "";
        public NoticeKind Notice = NoticeKind.Hint;
        public string StatusText = "";
        public bool StatusIsError;
        public Color StatusColor = Palette.Muted;
        public Color StatusDotColor = Palette.Success;
        public string CenterHelpText = "保持窗口当前位置；需要居中时再打开。";
    }

    // 界面状态映射：是否允许、是否超尺寸和输入错误类型由 Domain 判断，这里负责翻译成文字和颜色。
    internal static class UiStateLogic
    {
        public const string InvalidDimensionMessage = "宽度和高度需为 1–10000 之间的整数";

        public static UiSnapshot Resolve(bool hasSelection, string widthText, string heightText,
            int workAreaWidth, int workAreaHeight, bool centerChecked,
            string actionMessage, bool actionIsError)
        {
            UiSnapshot snap = new UiSnapshot();
            WindowAdjustmentDecision decision = WindowAdjustmentRules.Evaluate(
                hasSelection, widthText, heightText, workAreaWidth, workAreaHeight, centerChecked);
            int width = decision.Width;
            int height = decision.Height;
            snap.Selected = decision.HasSelection;
            snap.CenterChecked = decision.CenterAfterResize;
            snap.CenterHelpText = !decision.HasSelection
                ? "先选择窗口。"
                : (decision.CenterAfterResize
                    ? "调整后放到当前屏幕中央。"
                    : "保持当前位置。");

            // 1. 未选择窗口
            if (decision.Issue == WindowAdjustmentIssue.NoSelection)
            {
                snap.CanApply = false;
                snap.ApplyText = "应用分辨率";
                snap.Notice = NoticeKind.Hint;
                snap.NoticeText = "先在左侧选择一个窗口，再设置尺寸。";
                if (actionIsError && !string.IsNullOrEmpty(actionMessage))
                {
                    snap.StatusText = actionMessage;
                    SetStatusError(snap, true);
                }
                else
                {
                    snap.StatusText = string.IsNullOrEmpty(actionMessage) ? "请选择一个窗口开始" : actionMessage;
                    SetStatusError(snap, false);
                    snap.StatusDotColor = Palette.Muted;
                }
                return snap;
            }

            // 2. 已选择但输入非法：优先级最高，永远显示输入错误，绝不让位给旧动作消息
            if (decision.Issue == WindowAdjustmentIssue.InvalidDimensions)
            {
                snap.CanApply = false;
                snap.ApplyText = "应用分辨率";
                snap.Notice = NoticeKind.Error;
                snap.NoticeText = InvalidDimensionMessage + "。";
                snap.StatusText = InvalidDimensionMessage;
                SetStatusError(snap, true);
                return snap;
            }

            // 3. 已选择且输入合法
            snap.Oversize = decision.Oversize;
            snap.CanApply = decision.CanApply;
            snap.ApplyText = "应用 " + width + " × " + height +
                (decision.CenterAfterResize ? " 并居中" : "");

            if (snap.Oversize)
            {
                snap.Notice = NoticeKind.Warning;
                snap.NoticeText = "大于当前屏幕工作区（" + workAreaWidth + " × " + workAreaHeight +
                    "），可能覆盖任务栏。";
            }
            else
            {
                snap.Notice = NoticeKind.Hint;
                snap.NoticeText = "双击左侧窗口可直接居中 · 预设只填数值";
            }

            // 若旧错误只是“输入非法”而当前输入已恢复合法，直接忽略过期输入错误，继续走正常分支。
            bool staleInputError = actionIsError && !string.IsNullOrEmpty(actionMessage) &&
                actionMessage.IndexOf("1–10000", StringComparison.Ordinal) >= 0;
            if (staleInputError)
            {
                snap.StatusText = snap.Oversize ? "超出工作区，仍可应用" : "准备就绪";
                SetStatusError(snap, false);
                snap.StatusDotColor = snap.Oversize ? Palette.Muted : Palette.Success;
            }
            else if (actionIsError && !string.IsNullOrEmpty(actionMessage))
            {
                // 例如刚才点击应用时目标窗口无响应/权限不足：保留动作失败原因
                snap.StatusText = actionMessage;
                SetStatusError(snap, true);
            }
            else if (!string.IsNullOrEmpty(actionMessage))
            {
                snap.StatusText = actionMessage;
                SetStatusError(snap, actionIsError);
                if (!actionIsError) snap.StatusDotColor = Palette.Success;
            }
            else
            {
                snap.StatusText = snap.Oversize ? "超出工作区，仍可应用" : "准备就绪";
                SetStatusError(snap, false);
                snap.StatusDotColor = snap.Oversize ? Palette.Muted : Palette.Success;
            }
            return snap;
        }

        private static void SetStatusError(UiSnapshot snap, bool error)
        {
            snap.StatusIsError = error;
            snap.StatusColor = error ? Palette.Error : Palette.Muted;
            if (error) snap.StatusDotColor = Palette.Error;
        }

    }

    // 纯数学插值：保证缓动两端精确为 0/1、动画中途打断时按当前进度连续改向。
    internal static class MotionMath
    {
        public static float EaseOut(float t)
        {
            if (t <= 0F) return 0F;
            if (t >= 1F) return 1F;
            // 逼近 cubic-bezier(0.2, 0, 0, 1) 的强 ease-out 曲线：起步快、收尾柔和、无过冲
            float inv = 1F - t;
            return 1F - inv * inv * inv * inv;
        }

        public static float Advance(float current, float target, int elapsedMs, int durationMs)
        {
            if (durationMs <= 0 || elapsedMs >= durationMs) return target;
            if (elapsedMs <= 0) return current;
            float remaining = 1F - (float)elapsedMs / durationMs;
            // 指数衰减 + ease-out 混合，按剩余进度推进，天然可打断且不跳变
            float step = 1F - (float)Math.Pow(remaining, 2.4);
            float clamped = step < 0F ? 0F : (step > 1F ? 1F : step);
            return current + (target - current) * clamped;
        }

        internal static bool IsRunning(float current, float target)
        {
            return Math.Abs(target - current) > 0.004F;
        }
    }

    // 界面只向启动组装层要“系统是否允许动画”，自己不直接读取系统设置。
    internal static class MotionSettings
    {
        private static Func<bool> provider = delegate { return true; };

        internal static void UseProvider(Func<bool> animationSetting)
        {
            provider = animationSetting ?? delegate { return true; };
        }

        public static bool AnimationsEnabled()
        {
            return provider();
        }
    }

    // 共享动画时钟：只有订阅者存在时才运行，控件销毁或动画结束自动摘除。
    internal sealed class AnimationClock
    {
        private sealed class Entry
        {
            public Control Owner;
            public Action<int> Tick;
        }

        private static readonly AnimationClock Instance = new AnimationClock();
        private readonly List<Entry> entries = new List<Entry>();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private int lastTick;

        public static AnimationClock Shared { get { return Instance; } }

        private AnimationClock()
        {
            timer.Interval = 16;
            timer.Tick += delegate
            {
                int now = Environment.TickCount;
                int delta = lastTick == 0 ? 16 : now - lastTick;
                if (delta < 1) delta = 1;
                if (delta > 64) delta = 64;
                lastTick = now;
                TickAll(delta);
            };
        }

        public void Register(Control owner, Action<int> onTick)
        {
            if (owner == null || onTick == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                if (ReferenceEquals(entries[i].Owner, owner))
                {
                    entries[i].Tick = onTick;
                    StartIfNeeded();
                    return;
                }
            }
            entries.Add(new Entry { Owner = owner, Tick = onTick });
            owner.Disposed += delegate { Unregister(owner); };
            StartIfNeeded();
        }

        public void Unregister(Control owner)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(entries[i].Owner, owner)) entries.RemoveAt(i);
            }
            if (entries.Count == 0)
            {
                timer.Stop();
                lastTick = 0;
            }
        }

        private void StartIfNeeded()
        {
            if (entries.Count == 0 || timer.Enabled) return;
            lastTick = Environment.TickCount;
            timer.Start();
        }

        private void TickAll(int deltaMs)
        {
            Entry[] snapshot = entries.ToArray();
            foreach (Entry entry in snapshot)
            {
                if (entry.Owner.IsDisposed || !entries.Contains(entry))
                {
                    entries.Remove(entry);
                    continue;
                }
                if (!entry.Owner.Visible && entry.Owner.IsHandleCreated == false)
                {
                    // 尚未显示的控件只在自身要求下保持动画；列表内部隐藏项不强制绘制
                    continue;
                }
                try { entry.Tick(deltaMs); }
                catch { entries.Remove(entry); }
            }
            if (entries.Count == 0)
            {
                timer.Stop();
                lastTick = 0;
            }
        }
    }

    internal static class DrawKit
    {
        public static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Min(radius * 2, Math.Min(Math.Abs(bounds.Width), Math.Abs(bounds.Height)));
            if (diameter <= 2 || bounds.Width <= 0 || bounds.Height <= 0)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }
            int r = diameter;
            RectangleF arc = new RectangleF(bounds.X, bounds.Y, r, r);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - r;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - r;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Rectangle bounds, int radius, Color color)
        {
            if (color.A == 0 || bounds.Width <= 0 || bounds.Height <= 0) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundRect(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPath(brush, path);
            g.SmoothingMode = old;
        }

        public static void StrokeRound(Graphics g, Rectangle bounds, int radius, Color color, float width)
        {
            if (color.A == 0 || bounds.Width <= 1 || bounds.Height <= 1) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(
                bounds.X + (width - 1) * 0.5f,
                bounds.Y + (width - 1) * 0.5f,
                bounds.Width - width,
                bounds.Height - width);
            int rad = Math.Max(1, radius - (int)((width - 1) * 0.5f));
            using (GraphicsPath path = RoundRectF(rect, rad))
            using (Pen pen = new Pen(color, width))
            {
                pen.Alignment = PenAlignment.Center;
                g.DrawPath(pen, path);
            }
            g.SmoothingMode = old;
        }

        public static GraphicsPath RoundRectF(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2F, Math.Min(Math.Abs(bounds.Width), Math.Abs(bounds.Height)));
            if (d <= 1F || bounds.Width <= 0F || bounds.Height <= 0F)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }
            RectangleF arc = new RectangleF(bounds.X, bounds.Y, d, d);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillCircle(Graphics g, float cx, float cy, float r, Color color)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(color))
                g.FillEllipse(brush, cx - r, cy - r, r * 2F, r * 2F);
            g.SmoothingMode = old;
        }

        // 矢量线条图标：统一在 16×16 网格、1.5px 线宽绘制，绝不使用字体符号。
        public static void DrawGlyph(Graphics g, string kind, RectangleF box, Color color, float stroke)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(color, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                float x = box.X, y = box.Y, w = box.Width, h = box.Height;
                if (kind == "refresh")
                {
                    DrawRefreshArc(g, pen, new RectangleF(x + w * 0.17f, y + h * 0.17f, w * 0.66f, h * 0.66f), 300f);
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        g.FillPolygon(b, new PointF[] {
                            new PointF(x + w * 0.86f, y + h * 0.10f),
                            new PointF(x + w * 0.50f, y + h * 0.16f),
                            new PointF(x + w * 0.80f, y + h * 0.44f)
                        });
                    }
                }
                else if (kind == "download")
                {
                    // 向下箭头 + 底部托盘：语义“获取新版本”
                    g.DrawLine(pen, x + w * 0.5f, y + h * 0.14f, x + w * 0.5f, y + h * 0.62f);
                    g.DrawLine(pen, x + w * 0.29f, y + h * 0.43f, x + w * 0.5f, y + h * 0.64f);
                    g.DrawLine(pen, x + w * 0.71f, y + h * 0.43f, x + w * 0.5f, y + h * 0.64f);
                    g.DrawLine(pen, x + w * 0.2f, y + h * 0.84f, x + w * 0.8f, y + h * 0.84f);
                }
                else if (kind == "cross")
                {
                    g.DrawLine(pen, x + w * 0.28f, y + h * 0.28f, x + w * 0.72f, y + h * 0.72f);
                    g.DrawLine(pen, x + w * 0.72f, y + h * 0.28f, x + w * 0.28f, y + h * 0.72f);
                }
                else if (kind == "warn")
                {
                    PointF[] tri = new PointF[] {
                        new PointF(x + w * 0.5f, y + h * 0.13f),
                        new PointF(x + w * 0.9f, y + h * 0.83f),
                        new PointF(x + w * 0.1f, y + h * 0.83f)
                    };
                    g.DrawPolygon(pen, tri);
                    g.DrawLine(pen, x + w * 0.5f, y + h * 0.37f, x + w * 0.5f, y + h * 0.61f);
                    FillCircle(g, x + w * 0.5f, y + h * 0.73f, stroke * 0.48f, color);
                }
                else if (kind == "info")
                {
                    using (Pen ring = new Pen(color, stroke))
                    {
                        ring.StartCap = LineCap.Round;
                        ring.EndCap = LineCap.Round;
                        g.DrawEllipse(ring, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                    }
                    g.DrawLine(pen, x + w * 0.5f, y + h * 0.45f, x + w * 0.5f, y + h * 0.68f);
                    FillCircle(g, x + w * 0.5f, y + h * 0.33f, stroke * 0.48f, color);
                }
                else if (kind == "check")
                {
                    PointF[] pts = new PointF[] {
                        new PointF(x + w * 0.22f, y + h * 0.53f),
                        new PointF(x + w * 0.43f, y + h * 0.73f),
                        new PointF(x + w * 0.78f, y + h * 0.30f)
                    };
                    g.DrawLines(pen, pts);
                }
            }
            g.SmoothingMode = old;
        }

        private static void DrawRefreshArc(Graphics g, Pen pen, RectangleF rect, float sweep)
        {
            // 留出右上角箭头位置，圆弧从 35° 起扫 300°
            g.DrawArc(pen, rect, 35f, sweep);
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
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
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
            // 始终用父容器不透明底色铺满，避免父容器为 Transparent 时角落残留旧像素。
            Color back = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            if (back.A < 255) back = Palette.Card;
            using (SolidBrush brush = new SolidBrush(back))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            DrawKit.FillRound(e.Graphics, bounds, Height / 2, BackColor);
            if (lineColor.A > 0)
                DrawKit.StrokeRound(e.Graphics, bounds, Height / 2, lineColor, 1F);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal enum ButtonVisualKind
    {
        Primary,
        Secondary,
        Quiet
    }

    internal sealed class ActionButton : Control
    {
        private readonly ButtonVisualKind kind;
        private bool hovered;
        private bool pressed;
        private bool isDefault;
        private string glyph;
        private float glyphSpin;
        private float hoverAmount;
        private float pressAmount;
        private bool glyphSpinning;

        public ActionButton(ButtonVisualKind style, string text)
        {
            kind = style;
            Text = text;
            Font = Ui.Font(style == ButtonVisualKind.Primary ? 10.5F : 9.5F,
                style == ButtonVisualKind.Primary ? FontStyle.Bold : FontStyle.Regular);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Size = new Size(100, 38);
        }

        public override string Text
        {
            get { return base.Text; }
            set { if (base.Text != value) { base.Text = value; Invalidate(); } }
        }

        public bool IsDefault
        {
            get { return isDefault; }
            set { isDefault = value; Invalidate(); }
        }

        public string Glyph
        {
            get { return glyph; }
            set { glyph = value; Invalidate(); }
        }

#if SELF_TEST
        public void TriggerClickForTest() { OnClick(EventArgs.Empty); }
#endif

        public void SetSpinning(bool spinning)
        {
            if (glyphSpinning == spinning) return;
            glyphSpinning = spinning;
            if (!spinning) glyphSpin = 0F;
            if (spinning) AnimationClock.Shared.Register(this, OnSpinTick);
            else { AnimationClock.Shared.Unregister(this); Invalidate(); }
        }

        private void OnSpinTick(int deltaMs)
        {
            glyphSpin = (glyphSpin + deltaMs * 0.36F) % 360F;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            StartAnimation();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            pressed = false;
            StartAnimation();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                pressed = true;
                StartAnimation();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (pressed)
            {
                pressed = false;
                StartAnimation();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled && !pressed)
            {
                pressed = true;
                StartAnimation();
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (pressed && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                pressed = false;
                StartAnimation();
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                hovered = false;
                pressed = false;
                hoverAmount = 0F;
                pressAmount = 0F;
                AnimationClock.Shared.Unregister(this);
            }
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            pressed = false;
            StartAnimation();
        }

        private void StartAnimation()
        {
            if (!Enabled || !MotionSettings.AnimationsEnabled() || !Visible)
            {
                hoverAmount = hovered && Enabled ? 1F : 0F;
                pressAmount = pressed && Enabled ? 1F : 0F;
                AnimationClock.Shared.Unregister(this);
                Invalidate();
                return;
            }
            AnimationClock.Shared.Register(this, OnAnimTick);
        }

        private void OnAnimTick(int deltaMs)
        {
            float targetHover = hovered && Enabled ? 1F : 0F;
            float targetPress = pressed && Enabled ? 1F : 0F;
            hoverAmount = MotionMath.Advance(hoverAmount, targetHover, deltaMs, 140);
            pressAmount = MotionMath.Advance(pressAmount, targetPress, deltaMs, 110);
            if (!MotionMath.IsRunning(hoverAmount, targetHover) &&
                !MotionMath.IsRunning(pressAmount, targetPress))
            {
                hoverAmount = targetHover;
                pressAmount = targetPress;
                AnimationClock.Shared.Unregister(this);
            }
            Invalidate();
        }

        private void ResolveColors(out Color bg, out Color fg, out Color border)
        {
            if (!Enabled)
            {
                if (kind == ButtonVisualKind.Primary)
                {
                    bg = Palette.DisabledBg; fg = Palette.DisabledText; border = Palette.DisabledBg;
                }
                else if (kind == ButtonVisualKind.Quiet)
                {
                    bg = Color.Transparent; fg = Palette.DisabledText; border = Color.Transparent;
                }
                else
                {
                    bg = Palette.DisabledBg; fg = Palette.DisabledText; border = Palette.Line;
                }
                return;
            }
            if (kind == ButtonVisualKind.Primary)
            {
                bg = Palette.Blend(Palette.Accent, Palette.AccentHover, hoverAmount);
                bg = Palette.Blend(bg, Palette.AccentPressed, pressAmount);
                fg = Color.White;
                border = bg;
            }
            else if (kind == ButtonVisualKind.Quiet)
            {
                Color idle = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
                bg = Palette.Blend(idle, Palette.RowHover, hoverAmount);
                bg = Palette.Blend(bg, Palette.SoftHover, pressAmount);
                fg = Palette.Text;
                border = Color.Transparent;
            }
            else
            {
                bg = Palette.Blend(Palette.Card, Palette.Soft, hoverAmount);
                bg = Palette.Blend(bg, Palette.SoftHover, pressAmount);
                fg = Palette.Text;
                border = Palette.Blend(Palette.LineStrong, Palette.FocusRing, hoverAmount * 0.45F);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color parentBack = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            if (parentBack.A < 255) parentBack = Palette.Card;
            using (SolidBrush brush = new SolidBrush(parentBack))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color bg, fg, border;
            ResolveColors(out bg, out fg, out border);
            Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = kind == ButtonVisualKind.Quiet ? 8 : 10;

            if (bg.A > 0)
                DrawKit.FillRound(e.Graphics, outer, radius, bg);
            if (border.A > 0)
                DrawKit.StrokeRound(e.Graphics, outer, radius, border, 1F);

            if ((Focused && ShowFocusCues) || (isDefault && kind == ButtonVisualKind.Primary && Enabled))
            {
                Color ring = (Focused && ShowFocusCues) ? Palette.FocusRing : Color.FromArgb(90, 255, 255, 255);
                DrawKit.StrokeRound(e.Graphics, outer, radius, ring, 1.4F);
            }

            Size textSize = TextRenderer.MeasureText(e.Graphics, Text, Font,
                new Size(2000, 200), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            int totalW = textSize.Width;
            bool hasGlyph = !string.IsNullOrEmpty(glyph);
            int glyphBox = 16;
            if (hasGlyph) totalW += glyphBox + 6;
            int startX = (Width - totalW) / 2;
            if (startX < 6) startX = 6;

            if (hasGlyph)
            {
                GraphicsState state = e.Graphics.Save();
                float cx = startX + glyphBox * 0.5f;
                float cy = Height * 0.5f;
                if (glyphSpinning && MotionSettings.AnimationsEnabled())
                {
                    e.Graphics.TranslateTransform(cx, cy);
                    e.Graphics.RotateTransform(glyphSpin);
                    e.Graphics.TranslateTransform(-cx, -cy);
                }
                DrawKit.DrawGlyph(e.Graphics, glyph,
                    new RectangleF(startX, cy - glyphBox * 0.5f, glyphBox, glyphBox), fg, 1.5F);
                e.Graphics.Restore(state);
                startX += glyphBox + 6;
            }

            Rectangle textRect = new Rectangle(startX, 0, Width - startX - 2, Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            BackColor = Palette.Canvas;
            // 14px 内边距让直角子面板完全落在圆角内切区域之外，父控件先画圆角白卡+边框，子控件永远不会盖住圆角或边线。
            Padding = new Padding(12, 2, 12, 4);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Canvas;
            if (outer.A < 255) outer = Palette.Canvas;
            using (SolidBrush brush = new SolidBrush(outer))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
            DrawKit.FillRound(pevent.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 14, Palette.Card);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 上下左右边界 1px 灰线；子控件受 Padding 约束不会覆盖左/右/底边，顶边在子控件之上因此需防止顶部白块压线：
            // 顶部 shell 第一行是标题栏（header.Margin 让出 1px 顶部间距给边框），此处正常画线即可。
            DrawKit.StrokeRound(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 14, Palette.Line, 1F);
        }
    }

    internal sealed class FieldPanel : Panel
    {
        private readonly TextBox input;
        private readonly Label caption;
        private readonly Label unit;
        private bool hovered;
        private float hoverAmount;
        private float focusAmount;

        public FieldPanel(string captionText, string unitText, TextBox textBox)
        {
            DoubleBuffered = true;
            BackColor = Palette.Field;
            Dock = DockStyle.Fill;
            Margin = new Padding(0);
            Padding = new Padding(14, 7, 14, 6);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            input = textBox;
            input.BorderStyle = BorderStyle.None;
            input.TextAlign = HorizontalAlignment.Right;
            input.Font = Ui.DigitFont(22F);
            input.ForeColor = Palette.Text;
            input.BackColor = Palette.Field;
            input.Margin = new Padding(0);
            input.Dock = DockStyle.None;
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            input.MinimumSize = new Size(0, 36);
            input.GotFocus += delegate { FocusChanged(); };
            input.LostFocus += delegate { FocusChanged(); };
            input.EnabledChanged += delegate { ApplyTone(); };
            input.MouseEnter += delegate { hovered = true; StartFieldAnimation(); };
            input.MouseLeave += delegate { hovered = CursorInside(); StartFieldAnimation(); };
            input.Click += delegate { if (input.Enabled) input.SelectAll(); };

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

            caption = Ui.Label(captionText, 9F, Palette.Muted);
            caption.Anchor = AnchorStyles.Left;
            caption.Margin = new Padding(0);
            unit = Ui.Label(unitText, 9F, Palette.Muted);
            unit.Anchor = AnchorStyles.Right;
            unit.Margin = new Padding(0);
            caption.MouseEnter += delegate { hovered = true; StartFieldAnimation(); };
            unit.MouseEnter += delegate { hovered = true; StartFieldAnimation(); };
            caption.MouseLeave += delegate { hovered = CursorInside(); StartFieldAnimation(); };
            unit.MouseLeave += delegate { hovered = CursorInside(); StartFieldAnimation(); };

            grid.Controls.Add(caption, 0, 0);
            grid.Controls.Add(unit, 1, 0);
            grid.Controls.Add(input, 0, 1);
            grid.SetColumnSpan(input, 2);
            Controls.Add(grid);
            ApplyTone();
        }

        private bool CursorInside()
        {
            Point pt = PointToClient(Cursor.Position);
            return ClientRectangle.Contains(pt);
        }

        private void FocusChanged()
        {
            ApplyTone();
            StartFieldAnimation();
        }

        private void StartFieldAnimation()
        {
            if (!MotionSettings.AnimationsEnabled())
            {
                hoverAmount = hovered && input.Enabled ? 1F : 0F;
                focusAmount = input.Focused ? 1F : 0F;
                ApplyTone();
                Invalidate();
                return;
            }
            AnimationClock.Shared.Register(this, OnFieldTick);
        }

        private void OnFieldTick(int deltaMs)
        {
            float targetHover = hovered && input.Enabled ? 1F : 0F;
            float targetFocus = input.Focused && input.Enabled ? 1F : 0F;
            hoverAmount = MotionMath.Advance(hoverAmount, targetHover, deltaMs, 140);
            focusAmount = MotionMath.Advance(focusAmount, targetFocus, deltaMs, 160);
            ApplyTone();
            if (!MotionMath.IsRunning(hoverAmount, targetHover) &&
                !MotionMath.IsRunning(focusAmount, targetFocus))
            {
                hoverAmount = targetHover;
                focusAmount = targetFocus;
                AnimationClock.Shared.Unregister(this);
            }
            Invalidate();
        }

        private void ApplyTone()
        {
            bool on = input.Enabled;
            Color baseBg = on
                ? Palette.Blend(Palette.Field, Palette.Soft, hoverAmount * 0.7F)
                : Palette.Soft;
            BackColor = baseBg;
            input.BackColor = baseBg;
            input.ForeColor = on ? Palette.Text : Palette.DisabledText;
            caption.ForeColor = on ? Palette.Muted : Palette.DisabledText;
            unit.ForeColor = caption.ForeColor;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            StartFieldAnimation();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = CursorInside();
            StartFieldAnimation();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color parentBack = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            using (SolidBrush brush = new SolidBrush(parentBack))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
            DrawKit.FillRound(pevent.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 10, BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle border = new Rectangle(0, 0, Width - 1, Height - 1);
            Color idleLine = input.Enabled ? Palette.FieldLine : Palette.Line;
            Color line = Palette.Blend(idleLine, Palette.Accent, focusAmount);
            DrawKit.StrokeRound(e.Graphics, border, 10, line, focusAmount > 0.5F ? 1.4F : 1F);
            if (focusAmount > 0.02F)
            {
                Color halo = Palette.Blend(Palette.Card, Color.FromArgb(55, Palette.FocusRing), focusAmount);
                DrawKit.StrokeRound(e.Graphics, border, 10, halo, 2.5F);
            }
        }
    }

    internal sealed class SwitchCheck : Control
    {
        private bool isChecked;
        private bool hovered;
        private bool pressed;
        private float progress;
        private float hoverAmount;
        private float pressAmount;

        public event EventHandler CheckedChanged;

        public SwitchCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(44, 24);
            MinimumSize = new Size(44, 24);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleName = "应用后居中到当前屏幕";
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                AccessibleDefaultActionDescription = isChecked ? "关闭" : "打开";
                StartSwitchAnimation();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void SyncImmediate()
        {
            progress = isChecked ? 1F : 0F;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            // 鼠标和键盘统一定义在 MouseUp / KeyDown 中处理，避免双击翻转。
            base.OnClick(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                pressed = true;
                StartSwitchAnimation();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool wasPressed = pressed;
            pressed = false;
            if (wasPressed && Enabled && ClientRectangle.Contains(e.Location))
                Checked = !Checked;
            StartSwitchAnimation();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            StartSwitchAnimation();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            pressed = false;
            StartSwitchAnimation();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled)
            {
                pressed = true;
                StartSwitchAnimation();
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && pressed && Enabled)
            {
                pressed = false;
                Checked = !Checked;
                e.Handled = true;
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || keyData == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                hovered = false;
                pressed = false;
                hoverAmount = 0F;
                pressAmount = 0F;
            }
            StartSwitchAnimation();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            pressed = false;
            StartSwitchAnimation();
        }

        private void StartSwitchAnimation()
        {
            if (!MotionSettings.AnimationsEnabled() || !Visible)
            {
                progress = isChecked ? 1F : 0F;
                hoverAmount = hovered && Enabled ? 1F : 0F;
                pressAmount = pressed && Enabled ? 1F : 0F;
                AnimationClock.Shared.Unregister(this);
                Invalidate();
                return;
            }
            AnimationClock.Shared.Register(this, OnSwitchTick);
        }

        private void OnSwitchTick(int deltaMs)
        {
            float targetProgress = isChecked ? 1F : 0F;
            float targetHover = hovered && Enabled ? 1F : 0F;
            float targetPress = pressed && Enabled ? 1F : 0F;
            progress = MotionMath.Advance(progress, targetProgress, deltaMs, 180);
            hoverAmount = MotionMath.Advance(hoverAmount, targetHover, deltaMs, 130);
            pressAmount = MotionMath.Advance(pressAmount, targetPress, deltaMs, 100);
            if (!MotionMath.IsRunning(progress, targetProgress) &&
                !MotionMath.IsRunning(hoverAmount, targetHover) &&
                !MotionMath.IsRunning(pressAmount, targetPress))
            {
                progress = targetProgress;
                hoverAmount = targetHover;
                pressAmount = targetPress;
                AnimationClock.Shared.Unregister(this);
            }
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color parentBack = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            if (parentBack.A < 255) parentBack = Palette.Card;
            using (SolidBrush brush = new SolidBrush(parentBack))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color trackOff = Enabled
                ? Palette.Blend(Color.FromArgb(0xCF, 0xD6, 0xE2), Color.FromArgb(0xBC, 0xC5, 0xD4), hoverAmount)
                : Color.FromArgb(0xE4, 0xE8, 0xF0);
            Color trackOn = Enabled
                ? Palette.Blend(Palette.Accent, Palette.AccentHover, hoverAmount * 0.7F)
                : Color.FromArgb(0xD5, 0xDD, 0xF2);
            Color track = Palette.Blend(trackOff, trackOn, progress);

            Rectangle trackRect = new Rectangle(0, 1, Width - 1, 22);
            DrawKit.FillRound(e.Graphics, trackRect, 11, track);

            if (Focused && ShowFocusCues)
                DrawKit.StrokeRound(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 12,
                    Palette.FocusRing, 1.4F);

            // 按压时圆球轻微拉长，轨道进度与颜色严格同步
            float travel = 18F * progress;
            float diameter = pressed && Enabled ? 19F : 18F;
            float left = 3F + travel - (pressed && Enabled ? (isChecked ? diameter - 18F : 0F) : 0F);
            float cx = left + diameter * 0.5F;
            float cy = 12F;
            DrawKit.FillCircle(e.Graphics, cx + 0.5F, cy + 0.8F, diameter * 0.5F, Color.FromArgb(38, 0, 0, 0));
            DrawKit.FillCircle(e.Graphics, cx, cy, diameter * 0.5F, Color.White);
        }
    }

    internal sealed class NoticePanel : Panel
    {
        private string message = "";
        private NoticeKind kind = NoticeKind.Hint;
        private float alpha = 1F;
        private string pendingText;
        private int fadeDirection = 1;

        public NoticePanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Ui.Font(9F);
            Margin = new Padding(0);
            BackColor = Palette.Soft;
            ApplyKindColors();
        }

        public NoticeKind Kind
        {
            get { return kind; }
            set
            {
                if (kind == value) return;
                kind = value;
                ApplyKindColors();
                Invalidate();
            }
        }

        private Color TargetFill()
        {
            if (kind == NoticeKind.Warning) return Palette.WarningBg;
            if (kind == NoticeKind.Error) return Color.FromArgb(0xFD, 0xF1, 0xF2);
            return Palette.Soft;
        }

        private Color TargetTextColor()
        {
            if (kind == NoticeKind.Warning) return Palette.Warning;
            if (kind == NoticeKind.Error) return Palette.Error;
            return Palette.Muted;
        }

        private Color TargetLineColor()
        {
            if (kind == NoticeKind.Warning) return Palette.WarningLine;
            if (kind == NoticeKind.Error) return Color.FromArgb(0xF3, 0xC2, 0xC7);
            return Palette.Line;
        }

        private void ApplyKindColors()
        {
            Invalidate();
        }

        public string Message
        {
            get { return message; }
            set
            {
                value = value ?? "";
                if (message == value && pendingText == null) return;
                if (!MotionSettings.AnimationsEnabled() || !IsHandleCreated || alpha <= 0.05F)
                {
                    message = value;
                    pendingText = null;
                    alpha = 1F;
                    fadeDirection = 1;
                    AnimationClock.Shared.Unregister(this);
                    Invalidate();
                    return;
                }
                if (alpha < 0.35F)
                {
                    // 已经很透明时直接换字，避免闪烁感
                    message = value;
                    pendingText = null;
                    fadeDirection = 1;
                    alpha = 0.35F;
                }
                else
                {
                    pendingText = value;
                    fadeDirection = -1;
                }
                AnimationClock.Shared.Register(this, OnFadeTick);
            }
        }

        private void OnFadeTick(int deltaMs)
        {
            if (fadeDirection < 0)
            {
                alpha -= deltaMs / 70F;
                if (alpha <= 0F)
                {
                    alpha = 0F;
                    if (pendingText != null) message = pendingText;
                    pendingText = null;
                    fadeDirection = 1;
                }
            }
            else
            {
                alpha += deltaMs / 125F;
                if (alpha >= 1F)
                {
                    alpha = 1F;
                    fadeDirection = 1;
                    AnimationClock.Shared.Unregister(this);
                }
            }
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            if (outer.A < 255) outer = Palette.Card;
            using (SolidBrush brush = new SolidBrush(outer))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
            Color fill = Palette.Blend(outer, TargetFill(), alpha);
            DrawKit.FillRound(pevent.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 10, fill);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Color outer = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            if (outer.A < 255) outer = Palette.Card;
            Color fill = Palette.Blend(outer, TargetFill(), alpha);
            Color lineColor = Palette.Blend(fill, TargetLineColor(), alpha);
            Rectangle border = new Rectangle(0, 0, Width - 1, Height - 1);
            DrawKit.StrokeRound(e.Graphics, border, 10, lineColor, 1F);

            Color iconColor = Palette.Blend(fill, TargetTextColor(), alpha);
            string glyph = kind == NoticeKind.Warning ? "warn" : (kind == NoticeKind.Error ? "cross" : "info");
            DrawKit.DrawGlyph(e.Graphics, glyph, new RectangleF(11F, (Height - 14F) * 0.5f, 14F, 14F), iconColor, 1.4F);

            Rectangle textRect = new Rectangle(32, 0, Math.Max(20, Width - 46), Height);
            Color textColor = Palette.Blend(fill, TargetTextColor(), alpha);
            TextRenderer.DrawText(e.Graphics, message, Font, textRect, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }


    internal static class Ui
    {
        public static Font Font(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
        }

        public static Font DigitFont(float size)
        {
            return new Font("Bahnschrift", size, FontStyle.Bold, GraphicsUnit.Point);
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

        public static Color EffectiveBackColor(Control control)
        {
            Control current = control;
            while (current != null)
            {
                Color c = current.BackColor;
                if (c.A == 255 && c != Color.Transparent) return c;
                current = current.Parent;
            }
            return Palette.Card;
        }
    }

    internal sealed class PresetButton : Control
    {
        private readonly Size size;
        private bool active;
        private bool hovered;
        private bool pressed;
        private float activeAmount;
        private float hoverAmount;
        private float pressAmount;

        public PresetButton(Size size)
        {
            this.size = size;
            Text = size.Width + "×" + size.Height;
            Tag = size;
            Font = Ui.Font(9F);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
        }

#if SELF_TEST
        public void TriggerClickForTest() { if (Enabled) OnClick(EventArgs.Empty); }
#endif

        public bool Active
        {
            get { return active; }
            set
            {
                if (active == value) return;
                active = value;
                StartPresetAnimation();
                Invalidate();
            }
        }

        private void StartPresetAnimation()
        {
            if (!MotionSettings.AnimationsEnabled() || !Visible || !Enabled)
            {
                hoverAmount = hovered && Enabled ? 1F : 0F;
                pressAmount = pressed && Enabled ? 1F : 0F;
                activeAmount = active ? 1F : 0F;
                AnimationClock.Shared.Unregister(this);
                Invalidate();
                return;
            }
            AnimationClock.Shared.Register(this, OnPresetTick);
        }

        private void OnPresetTick(int deltaMs)
        {
            float targetHover = hovered && Enabled ? 1F : 0F;
            float targetPress = pressed && Enabled ? 1F : 0F;
            float targetActive = active ? 1F : 0F;
            hoverAmount = MotionMath.Advance(hoverAmount, targetHover, deltaMs, 140);
            pressAmount = MotionMath.Advance(pressAmount, targetPress, deltaMs, 110);
            activeAmount = MotionMath.Advance(activeAmount, targetActive, deltaMs, 150);
            if (!MotionMath.IsRunning(hoverAmount, targetHover) &&
                !MotionMath.IsRunning(pressAmount, targetPress) &&
                !MotionMath.IsRunning(activeAmount, targetActive))
            {
                hoverAmount = targetHover;
                pressAmount = targetPress;
                activeAmount = targetActive;
                AnimationClock.Shared.Unregister(this);
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            StartPresetAnimation();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            pressed = false;
            StartPresetAnimation();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                pressed = true;
                StartPresetAnimation();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool wasPressed = pressed;
            pressed = false;
            if (wasPressed && Enabled && ClientRectangle.Contains(e.Location))
                OnClick(EventArgs.Empty);
            StartPresetAnimation();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled)
            {
                pressed = true;
                StartPresetAnimation();
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && pressed && Enabled)
            {
                pressed = false;
                OnClick(EventArgs.Empty);
                StartPresetAnimation();
                e.Handled = true;
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) { hovered = false; pressed = false; }
            StartPresetAnimation();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            pressed = false;
            StartPresetAnimation();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            using (SolidBrush brush = new SolidBrush(outer))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
            Rectangle inner = new Rectangle(0, 0, Width - 1, Height - 1);

            Color idleBg = Enabled ? Palette.Field : Palette.DisabledBg;
            Color hoverBg = Enabled ? Palette.SoftHover : Palette.DisabledBg;
            Color bg = Palette.Blend(idleBg, hoverBg, hoverAmount);
            bg = Palette.Blend(bg, Palette.AccentSoft, activeAmount);

            DrawKit.FillRound(pevent.Graphics, inner, 8, bg);
            if (activeAmount > 0.02F)
                DrawKit.StrokeRound(pevent.Graphics, inner, 8,
                    Palette.Blend(Palette.FieldLine, Palette.AccentBorder, activeAmount), 1F);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (pressAmount > 0.05F)
            {
                Rectangle inner = new Rectangle(0, 0, Width - 1, Height - 1);
                Color pressTint = active
                    ? Color.FromArgb((int)(36 * pressAmount), Palette.Accent)
                    : Color.FromArgb((int)(22 * pressAmount), Palette.Text);
                DrawKit.FillRound(e.Graphics, inner, 8, pressTint);
            }
            if (Focused && ShowFocusCues)
                DrawKit.StrokeRound(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 8, Palette.FocusRing, 1.4F);

            Color fg = !Enabled ? Palette.DisabledText : Palette.Blend(Palette.Text, Palette.Accent, activeAmount);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class StatusDot : Control
    {
        private Color dotColor = Palette.Success;

        public StatusDot()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(14, 22);
            Margin = new Padding(0, 0, 8, 0);
        }

        public Color DotColor
        {
            get { return dotColor; }
            set { if (dotColor != value) { dotColor = value; Invalidate(); } }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            DrawKit.FillCircle(e.Graphics, Width * 0.5F, Height * 0.5F, 3.6F, dotColor);
        }
    }

    // 双缓冲自绘窗口列表：替代原生 ListBox，避免悬停/选中过渡动画逐帧重绘时整片闪烁。
    // 支持鼠标/键盘选择、双击、滚轮与滚动条，并只重画发生变化的行。
    internal sealed class BufferedListView : Control
    {
        private readonly List<WindowItem> items = new List<WindowItem>();
        private readonly VScrollBar scrollBar = new VScrollBar();
        private int selectedIndex = -1;
        private int itemHeight = 60;
        private int updateDepth;
        private bool syncingScroll;

        public event DrawItemEventHandler DrawItem;
        public event EventHandler SelectedIndexChanged;

        public BufferedListView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.Selectable | ControlStyles.StandardClick |
                ControlStyles.StandardDoubleClick, true);
            DoubleBuffered = true;
            BackColor = Palette.Card;
            ForeColor = Palette.Text;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.List;
            AccessibleName = "可调整窗口列表";

            scrollBar.Dock = DockStyle.Right;
            scrollBar.Width = SystemInformation.VerticalScrollBarWidth;
            scrollBar.Visible = false;
            scrollBar.TabStop = false;
            scrollBar.SmallChange = itemHeight;
            scrollBar.ValueChanged += delegate { if (!syncingScroll) Invalidate(); };
            Controls.Add(scrollBar);
        }

        public List<WindowItem> Items { get { return items; } }

        public int ItemHeight
        {
            get { return itemHeight; }
            set
            {
                if (value < 1 || itemHeight == value) return;
                itemHeight = value;
                scrollBar.SmallChange = value;
                UpdateScrollBar();
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (value < 0 || value >= items.Count) value = -1;
                if (selectedIndex == value) return;
                int old = selectedIndex;
                selectedIndex = value;
                if (value >= 0) EnsureVisible(value);
                InvalidateRow(old);
                InvalidateRow(value);
                EventHandler handler = SelectedIndexChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public WindowItem SelectedItem
        {
            get { return selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : null; }
        }

        public bool IsDoubleBufferedForTest { get { return DoubleBuffered; } }
        public bool UsesOptimizedDoubleBufferForTest { get { return GetStyle(ControlStyles.OptimizedDoubleBuffer); } }

        public void ClearSelected() { SelectedIndex = -1; }
        public void BeginUpdate() { updateDepth++; }

        public void EndUpdate()
        {
            if (updateDepth <= 0) return;
            updateDepth--;
            if (updateDepth == 0) { UpdateScrollBar(); Invalidate(); }
        }

        public void ClearItems()
        {
            items.Clear();
            SelectedIndex = -1;
            if (updateDepth == 0) { UpdateScrollBar(); Invalidate(); }
        }

        public void AddItem(WindowItem item)
        {
            if (item == null) return;
            items.Add(item);
            if (updateDepth == 0) { UpdateScrollBar(); Invalidate(); }
        }

        public void ReplaceItem(int index, WindowItem item)
        {
            if (item == null || index < 0 || index >= items.Count) return;
            items[index] = item;
            if (updateDepth == 0) InvalidateRow(index);
        }

        private int ScrollOffset { get { return scrollBar.Visible ? scrollBar.Value : 0; } }

        private int RowAreaWidth { get { return Math.Max(1, ClientSize.Width - (scrollBar.Visible ? scrollBar.Width : 0)); } }

        public void InvalidateRow(int index)
        {
            if (index < 0 || index >= items.Count || !IsHandleCreated) return;
            int y = index * itemHeight - ScrollOffset;
            Rectangle rect = new Rectangle(0, y, RowAreaWidth, itemHeight);
            Rectangle client = ClientRectangle;
            rect.Intersect(client);
            if (!rect.IsEmpty) Invalidate(rect);
        }

        public int IndexFromPoint(Point point)
        {
            if (point.X < 0 || point.Y < 0 || point.X >= RowAreaWidth || point.Y >= ClientSize.Height) return -1;
            int index = (point.Y + ScrollOffset) / itemHeight;
            return index >= 0 && index < items.Count ? index : -1;
        }

        public Rectangle GetItemRectangle(int index)
        {
            if (index < 0 || index >= items.Count) return Rectangle.Empty;
            return new Rectangle(0, index * itemHeight - ScrollOffset, RowAreaWidth, itemHeight);
        }

        private void UpdateScrollBar()
        {
            int contentHeight = items.Count * itemHeight;
            int viewHeight = Math.Max(1, ClientSize.Height);
            bool needed = contentHeight > viewHeight;
            syncingScroll = true;
            try
            {
                if (scrollBar.Visible != needed) scrollBar.Visible = needed;
                scrollBar.Minimum = 0;
                scrollBar.SmallChange = Math.Max(1, itemHeight);
                scrollBar.LargeChange = viewHeight;
                scrollBar.Maximum = needed ? Math.Max(0, contentHeight - 1) : 0;
                int maxValue = Math.Max(0, contentHeight - viewHeight);
                if (scrollBar.Value > maxValue) scrollBar.Value = maxValue;
                if (!needed) scrollBar.Value = 0;
            }
            finally { syncingScroll = false; }
        }

        private void SetScrollValue(int value)
        {
            UpdateScrollBar();
            if (!scrollBar.Visible) return;
            int maxValue = Math.Max(0, items.Count * itemHeight - ClientSize.Height);
            if (value < 0) value = 0;
            if (value > maxValue) value = maxValue;
            if (scrollBar.Value == value) return;
            syncingScroll = true;
            try { scrollBar.Value = value; }
            finally { syncingScroll = false; }
            Invalidate();
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= items.Count) return;
            if (items.Count * itemHeight <= ClientSize.Height) return;
            int top = index * itemHeight;
            int bottom = top + itemHeight;
            int viewTop = ScrollOffset;
            int viewHeight = Math.Max(1, ClientSize.Height);
            if (top < viewTop) SetScrollValue(top);
            else if (bottom > viewTop + viewHeight) SetScrollValue(bottom - viewHeight);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScrollBar();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                int index = IndexFromPoint(e.Location);
                if (index >= 0) SelectedIndex = index;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!scrollBar.Visible) return;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0) lines = 3;
            int delta = -Math.Sign(e.Delta) * itemHeight * lines;
            SetScrollValue(ScrollOffset + delta);
            HandledMouseEventArgs handled = e as HandledMouseEventArgs;
            if (handled != null) handled.Handled = true;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Home ||
                keyData == Keys.End || keyData == Keys.PageUp || keyData == Keys.PageDown ||
                keyData == Keys.Enter)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down) { MoveSelection(1); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Up) { MoveSelection(-1); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Home) SelectItemByKeyboard(0, e);
            else if (e.KeyCode == Keys.End) SelectItemByKeyboard(items.Count - 1, e);
            else if (e.KeyCode == Keys.PageDown) SelectItemByKeyboard(selectedIndex + Math.Max(1, ClientSize.Height / itemHeight), e);
            else if (e.KeyCode == Keys.PageUp) SelectItemByKeyboard(selectedIndex - Math.Max(1, ClientSize.Height / itemHeight), e);
            base.OnKeyDown(e);
        }

        private void SelectItemByKeyboard(int target, KeyEventArgs e)
        {
            if (items.Count == 0) return;
            if (target < 0) target = 0;
            if (target >= items.Count) target = items.Count - 1;
            SelectedIndex = target;
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void MoveSelection(int delta)
        {
            if (items.Count == 0) return;
            int next = selectedIndex;
            if (next < 0) next = delta >= 0 ? 0 : items.Count - 1;
            else next += delta;
            if (next < 0) next = 0;
            if (next >= items.Count) next = items.Count - 1;
            SelectedIndex = next;
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            InvalidateRow(selectedIndex);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            InvalidateRow(selectedIndex);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            if (items.Count == 0)
            {
                DrawEmptyState(e.Graphics);
                return;
            }
            DrawItemEventHandler handler = DrawItem;
            if (handler == null) return;
            int offset = ScrollOffset;
            int first = Math.Max(0, offset / itemHeight);
            int last = Math.Min(items.Count - 1, (offset + ClientSize.Height) / itemHeight);
            int width = RowAreaWidth;
            for (int i = first; i <= last; i++)
            {
                Rectangle bounds = new Rectangle(0, i * itemHeight - offset, width, itemHeight);
                DrawItemState state = DrawItemState.None;
                if (i == selectedIndex)
                {
                    state |= DrawItemState.Selected;
                    if (Focused && ShowFocusCues) state |= DrawItemState.Focus;
                }
                DrawItemEventArgs args = new DrawItemEventArgs(e.Graphics, Font, bounds, i, state,
                    Palette.Card, Palette.Text);
                handler(this, args);
            }
        }

        private void DrawEmptyState(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int centerX = ClientSize.Width / 2;
            int centerY = ClientSize.Height / 2;
            Rectangle window = new Rectangle(centerX - 24, centerY - 46, 48, 32);
            using (Pen pen = new Pen(Palette.LineStrong, 1.3F))
            {
                pen.DashStyle = DashStyle.Dash;
                g.DrawRectangle(pen, window);
                g.DrawLine(pen, window.Left + 9, window.Top + 11, window.Right - 9, window.Top + 11);
            }
            using (Font title = Ui.Font(10F, FontStyle.Bold))
            using (Font hint = Ui.Font(9F))
            {
                Rectangle titleRect = new Rectangle(8, centerY, ClientSize.Width - 16, 24);
                TextRenderer.DrawText(g, "没有可调整的窗口", title, titleRect, Palette.Secondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                Rectangle hintRect = new Rectangle(8, centerY + 24, ClientSize.Width - 16, 22);
                TextRenderer.DrawText(g, "打开一个普通窗口后，点“刷新列表”", hint, hintRect, Palette.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly WindowAdjustmentService windowService;
        private readonly IWindowIconSource iconSource;
        private readonly UpdateService updateService;
        private readonly UserPreferences preferences;
        private readonly IGlobalHotKey globalHotKey;
        private static readonly Size[] Presets43 =
        {
            new Size(1920, 1440), new Size(1600, 1200), new Size(1280, 960)
        };
        private static readonly Size[] Presets169 =
        {
            new Size(1920, 1080), new Size(1600, 900), new Size(1280, 720)
        };

        private readonly BufferedListView windowList = new BufferedListView();
        private readonly Label countLabel = Ui.Label("0 个窗口", 9.25F, Palette.Muted);
        private readonly TextBox widthInput = MakeSizeInput("1280");
        private readonly TextBox heightInput = MakeSizeInput("720");
        private readonly SwitchCheck centerCheck = new SwitchCheck();
        private readonly Label centerHelp = Ui.Label("", 9F, Palette.Muted);
        private readonly ActionButton updateButton = new ActionButton(ButtonVisualKind.Quiet, "检查更新");
        private readonly ActionButton refreshButton = new ActionButton(ButtonVisualKind.Quiet, "刷新列表");
        private readonly ActionButton hotKeyButton = new ActionButton(ButtonVisualKind.Quiet, "快捷键 未设置");
        private readonly ActionButton clearHotKeyButton = new ActionButton(ButtonVisualKind.Quiet, "清除");
        private readonly ActionButton applyButton = new ActionButton(ButtonVisualKind.Primary, "应用分辨率");
        private readonly ActionButton centerButton = new ActionButton(ButtonVisualKind.Secondary, "仅居中");
        private readonly Label statusText = Ui.Label("请选择一个窗口开始", 9.5F, Palette.Muted);
        private readonly StatusDot statusDot = new StatusDot();
        private readonly ResizePreview resizePreview = new ResizePreview();
        private readonly List<PresetButton> presetButtons = new List<PresetButton>();
        private readonly List<Font> ownedFonts = new List<Font>();
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private bool exitingApplication;
        private bool hotKeyRecording;
        private bool hotKeyEffective;
        private HotKeyGesture? activeHotKey;
        private bool resourcesReleased;

        // 列表行悬停与选中过渡状态（按行索引平滑插值）
        private sealed class RowTone
        {
            public float Hover;
            public float Select;
        }
        private readonly Dictionary<int, RowTone> rowTones = new Dictionary<int, RowTone>();
        private int hoverRowIndex = -1;

        private IntPtr selectedHandle;
        private bool updatingInputs;
        private bool checkingUpdate;
        // 动作反馈消息：仅由点击/选择/动作结果写入；用户重新输入或条件变化时清除成功类旧消息。
        private string actionMessage = "";
        private bool actionIsError;

        private Font titleFont = Ui.Font(13F, FontStyle.Bold);
        private Font sectionTitleFont = Ui.Font(10.5F, FontStyle.Bold);
        private Font bodyFont = Ui.Font(10F);
        private Font bodyBoldFont = Ui.Font(10F, FontStyle.Bold);
        private Font helperFont = Ui.Font(9F);
        private Font ratioFont = Ui.Font(9.25F);
        private Font itemTitleFont = Ui.Font(10F);
        private Font itemSubFont = Ui.Font(9F);
        private Font itemPillFont = Ui.DigitFont(9.25F);
        private Font iconFallbackFont = Ui.Font(10F, FontStyle.Bold);

        internal MainForm(WindowAdjustmentService windowService, IWindowIconSource iconSource,
            UpdateService updateService, UserPreferences preferences, IGlobalHotKey globalHotKey)
        {
            this.windowService = windowService;
            this.iconSource = iconSource;
            this.updateService = updateService;
            this.preferences = preferences;
            this.globalHotKey = globalHotKey;
            centerCheck.Checked = preferences.CenterAfterResize;
            centerCheck.SyncImmediate();
            Text = SingleInstanceProtocol.MainWindowTitle;
            ClientSize = new Size(1040, 676);
            MinimumSize = new Size(920, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Palette.Canvas;
            Font = bodyFont;
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            KeyPreview = true;
            MaximizeBox = true;
            MinimizeBox = true;
            ownedFonts.Add(titleFont);
            ownedFonts.Add(sectionTitleFont);
            ownedFonts.Add(bodyFont);
            ownedFonts.Add(bodyBoldFont);
            ownedFonts.Add(helperFont);
            ownedFonts.Add(ratioFont);
            ownedFonts.Add(itemTitleFont);
            ownedFonts.Add(itemSubFont);
            ownedFonts.Add(itemPillFont);
            ownedFonts.Add(iconFallbackFont);
            try { Icon = Icon.ExtractAssociatedIcon(FormsApplication.ExecutablePath); } catch { }

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Palette.Canvas;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.Margin = new Padding(0);
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            Controls.Add(root);

            root.Controls.Add(BuildAppBar(), 0, 0);
            root.Controls.Add(BuildBody(), 0, 1);
            root.Controls.Add(BuildFooter(), 0, 2);

            centerCheck.CheckedChanged += delegate
            {
                // 手动拨动开关时清掉“已填入 1920×1080”之类的瞬时提示，换成当前目标说明
                actionMessage = "";
                actionIsError = false;
                try
                {
                    preferences.SetCenterAfterResize(centerCheck.Checked);
                }
                catch (Exception ex)
                {
                    SetStatus("未能保存居中设置：" + ex.Message, true);
                    return;
                }
                ApplyResolvedState();
            };
            widthInput.TextChanged += delegate { OnInputTextChanged(); };
            heightInput.TextChanged += delegate { OnInputTextChanged(); };
            KeyEventHandler enterToApply = delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    if (applyButton.Enabled) ApplyResolution();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            widthInput.KeyDown += enterToApply;
            heightInput.KeyDown += enterToApply;
            windowList.SelectedIndexChanged += delegate { OnSelectionChanged(); };
            windowList.DoubleClick += delegate
            {
                int idx = windowList.IndexFromPoint(windowList.PointToClient(Cursor.Position));
                if (idx >= 0 && idx < windowList.Items.Count) CenterOnly();
            };
            windowList.MouseMove += delegate(object s, MouseEventArgs e)
            {
                int idx = windowList.IndexFromPoint(e.Location);
                if (idx == hoverRowIndex) return;
                hoverRowIndex = idx;
                KickListAnimation();
            };
            windowList.MouseLeave += delegate
            {
                if (hoverRowIndex == -1) return;
                hoverRowIndex = -1;
                KickListAnimation();
            };
            windowList.Resize += delegate { windowList.Invalidate(true); };

            applyButton.Click += delegate { ApplyResolution(); };
            centerButton.Click += delegate { CenterOnly(); };
            applyButton.IsDefault = true;
            Shown += delegate
            {
                centerCheck.SyncImmediate();
                RefreshWindows(true);
            };
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (!exitingApplication && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    HideToTray();
                    return;
                }
                if (hotKeyRecording) CancelHotKeyRecording();
                checkingUpdate = false;
                updatingInProgress = false;
                updateButton.SetSpinning(false);
                AnimationClock.Shared.Unregister(this);
                AnimationClock.Shared.Unregister(windowList);
            };
            FormClosed += delegate
            {
                ReleaseTrayAndHotKey();
                foreach (Font f in ownedFonts) f.Dispose();
                iconSource.Clear();
            };
            SetSelected(false);
            InitializeTray();
            this.globalHotKey.Pressed += OnGlobalHotKeyPressed;
            this.globalHotKey.CaptureCompleted += OnHotKeyCaptureCompleted;
            Deactivate += delegate { if (hotKeyRecording) CancelHotKeyRecording(); };
            activeHotKey = preferences.CenterHotKey;
            RestoreActiveHotKey(true);
            UpdateHotKeyButton();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ReleaseTrayAndHotKey();
            base.Dispose(disposing);
        }



        private static TextBox MakeSizeInput(string text)
        {
            TextBox input = new TextBox();
            input.MaxLength = 5;
            input.Text = text;
            input.BorderStyle = BorderStyle.None;
            input.TextAlign = HorizontalAlignment.Right;
            input.Font = Ui.DigitFont(22F);
            input.ForeColor = Palette.Text;
            input.BackColor = Color.White;
            input.Margin = new Padding(0);
            input.ShortcutsEnabled = true;
            input.AccessibleName = text == "1280" ? "宽度" : "高度";
            return input;
        }

        private Control BuildAppBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Fill;
            bar.BackColor = Palette.Canvas;
            bar.Margin = new Padding(0);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.Padding = new Padding(20, 0, 20, 0);
            layout.Margin = new Padding(0);
            layout.ColumnCount = 7;
            layout.RowCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label version = new Label();
            version.Text = "v" + BuildInfo.CurrentVersion;
            version.Font = helperFont;
            version.ForeColor = Palette.Muted;
            version.AutoSize = true;
            version.Anchor = AnchorStyles.Left;
            version.Margin = new Padding(0);
            version.BackColor = Color.Transparent;

            updateButton.Anchor = AnchorStyles.Right;
            updateButton.Glyph = "download";
            updateButton.Size = new Size(120, 30);
            updateButton.Margin = new Padding(0);
            updateButton.Click += delegate { CheckForUpdate(); };

            refreshButton.Anchor = AnchorStyles.Right;
            refreshButton.Glyph = "refresh";
            refreshButton.Size = new Size(114, 30);
            refreshButton.Margin = new Padding(0);
            refreshButton.AccessibleName = "刷新";
            refreshButton.Click += delegate { RefreshWindows(true); };

            hotKeyButton.Anchor = AnchorStyles.Right;
            hotKeyButton.Size = new Size(132, 30);
            hotKeyButton.Margin = new Padding(0);
            hotKeyButton.AccessibleName = "设置全局快捷键";
            hotKeyButton.Click += delegate { StartHotKeyRecording(); };

            clearHotKeyButton.Anchor = AnchorStyles.Right;
            clearHotKeyButton.Size = new Size(56, 30);
            clearHotKeyButton.Margin = new Padding(8, 0, 0, 0);
            clearHotKeyButton.AccessibleName = "清除快捷键";
            clearHotKeyButton.Visible = false;
            clearHotKeyButton.Click += delegate { ClearHotKey(); };

            layout.Controls.Add(version, 0, 0);
            layout.Controls.Add(hotKeyButton, 1, 0);
            layout.Controls.Add(clearHotKeyButton, 2, 0);
            layout.Controls.Add(updateButton, 4, 0);
            layout.Controls.Add(refreshButton, 6, 0);
            bar.Controls.Add(layout);
            return bar;
        }

        private Control BuildBody()
        {
            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Palette.Canvas;
            body.Margin = new Padding(0);
            body.Padding = new Padding(18, 6, 18, 12);
            body.ColumnCount = 1;
            body.RowCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.Controls.Add(BuildWorkspace(), 0, 0);
            return body;
        }

        private Control BuildWorkspace()
        {
            CardPanel surface = new CardPanel();
            surface.Dock = DockStyle.Fill;
            surface.Margin = new Padding(0);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.BackColor = Palette.Card;
            grid.Margin = new Padding(0);
            grid.Padding = new Padding(0);
            grid.ColumnCount = 3;
            grid.RowCount = 1;
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 1));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));

            Panel divider = new Panel();
            divider.Dock = DockStyle.Fill;
            divider.BackColor = Palette.Line;
            divider.Margin = new Padding(0, 10, 0, 10);
            divider.TabStop = false;

            grid.Controls.Add(BuildWindowPane(), 0, 0);
            grid.Controls.Add(divider, 1, 0);
            grid.Controls.Add(BuildTargetPane(), 2, 0);
            surface.Controls.Add(grid);
            return surface;
        }

        private Control BuildPaneHead(string titleText, Label caption)
        {
            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Palette.Card;
            header.Margin = new Padding(0);
            header.Padding = new Padding(2, 0, 2, 0);
            header.ColumnCount = 3;
            header.RowCount = 1;
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Palette.FieldLine))
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            Label title = new Label();
            title.Text = titleText;
            title.Font = titleFont;
            title.ForeColor = Palette.Text;
            title.AutoSize = true;
            title.Anchor = AnchorStyles.Left;
            title.Margin = new Padding(0);
            title.BackColor = Color.Transparent;

            header.Controls.Add(title, 0, 0);
            if (caption != null)
            {
                caption.Anchor = AnchorStyles.Right;
                caption.Margin = new Padding(0);
                caption.TextAlign = ContentAlignment.MiddleRight;
                header.Controls.Add(caption, 2, 0);
            }
            return header;
        }

        private Control BuildWindowPane()
        {
            TableLayoutPanel pane = new TableLayoutPanel();
            pane.Dock = DockStyle.Fill;
            pane.BackColor = Palette.Card;
            pane.Margin = new Padding(0);
            pane.Padding = new Padding(0, 0, 6, 0);
            pane.ColumnCount = 1;
            pane.RowCount = 2;
            pane.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            pane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            windowList.Dock = DockStyle.Fill;
            windowList.BackColor = Palette.Card;
            windowList.ForeColor = Palette.Text;
            windowList.Font = bodyFont;
            windowList.ItemHeight = ScaleRowHeight();
            windowList.Margin = new Padding(0, 2, 0, 0);
            windowList.Cursor = Cursors.Hand;
            windowList.TabStop = true;
            windowList.DrawItem += DrawWindowItem;
            windowList.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && windowList.SelectedIndex >= 0)
                {
                    CenterOnly();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            pane.Controls.Add(BuildPaneHead("窗口", countLabel), 0, 0);
            pane.Controls.Add(windowList, 0, 1);
            return pane;
        }

        private int ScaleRowHeight()
        {
            int dpi = 96;
            try { dpi = DeviceDpi; } catch { }
            return (int)Math.Round(60F * dpi / 96F);
        }

        private Control BuildTargetPane()
        {
            TableLayoutPanel pane = new TableLayoutPanel();
            pane.Dock = DockStyle.Fill;
            pane.BackColor = Palette.Card;
            pane.Margin = new Padding(0);
            pane.Padding = new Padding(18, 0, 4, 2);
            pane.ColumnCount = 1;
            pane.RowCount = 7;
            pane.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            pane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

            resizePreview.Dock = DockStyle.Fill;
            resizePreview.Margin = new Padding(0, 4, 0, 8);

            pane.Controls.Add(BuildPaneHead("目标尺寸", null), 0, 0);
            pane.Controls.Add(resizePreview, 0, 1);
            pane.Controls.Add(BuildSizeInputs(), 0, 2);
            pane.Controls.Add(BuildPresetHead(), 0, 3);
            pane.Controls.Add(BuildPresetRow("16:9", Presets169), 0, 4);
            pane.Controls.Add(BuildPresetRow("4:3", Presets43), 0, 5);
            pane.Controls.Add(BuildCenterOption(), 0, 6);
            return pane;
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
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 24));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            FieldPanel left = new FieldPanel("宽度", "px", widthInput);
            FieldPanel right = new FieldPanel("高度", "px", heightInput);
            left.Margin = new Padding(0, 0, 0, 4);
            right.Margin = new Padding(0, 0, 0, 4);
            row.Controls.Add(left, 0, 0);
            Label times = Ui.Label("×", 11F, Palette.Muted);
            times.Anchor = AnchorStyles.None;
            times.Margin = new Padding(0);
            row.Controls.Add(times, 1, 0);
            row.Controls.Add(right, 2, 0);
            return row;
        }

        private Control BuildPresetHead()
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
            Label title = Ui.Label("快捷预设", 10F, Palette.Text, FontStyle.Bold);
            title.Font = sectionTitleFont;
            title.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            title.Margin = new Padding(0, 0, 10, 6);
            Label help = Ui.Label("先填入，确认后再应用", 9F, Palette.Muted);
            help.Font = helperFont;
            help.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            help.Margin = new Padding(0, 0, 0, 6);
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
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

            Label label = Ui.Label(caption, 9F, Palette.Muted);
            label.Font = ratioFont;
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(0);
            row.Controls.Add(label, 0, 0);
            for (int i = 0; i < sizes.Length; i++)
            {
                PresetButton chip = new PresetButton(sizes[i]);
                chip.Dock = DockStyle.Fill;
                chip.Margin = new Padding(i == 0 ? 0 : 6, 1, i == 2 ? 0 : 2, 3);
                chip.AccessibleName = chip.Text;
                presetButtons.Add(chip);
                Size captured = sizes[i];
                chip.Click += delegate
                {
                    updatingInputs = true;
                    widthInput.Text = captured.Width.ToString();
                    heightInput.Text = captured.Height.ToString();
                    updatingInputs = false;
                    SetStatus("已填入 " + captured.Width + " × " + captured.Height, false);
                    ApplyResolvedState();
                };
                row.Controls.Add(chip, i + 1, 0);
            }
            return row;
        }



        private static Control BuildDivider()
        {
            Panel holder = new Panel();
            holder.Dock = DockStyle.Fill;
            holder.BackColor = Palette.Card;
            holder.Margin = new Padding(0);
            Panel line = new Panel();
            line.Height = 1;
            line.BackColor = Palette.Line;
            line.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            line.Width = 100;
            line.Location = new Point(0, 15);
            line.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            holder.Resize += delegate { line.Width = holder.Width; };
            holder.Controls.Add(line);
            holder.Margin = new Padding(0);
            return holder;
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
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            centerCheck.Anchor = AnchorStyles.Left;
            centerCheck.Margin = new Padding(0, 1, 0, 0);
            layout.Controls.Add(centerCheck, 0, 0);

            TableLayoutPanel text = new TableLayoutPanel();
            text.Dock = DockStyle.Fill;
            text.BackColor = Color.Transparent;
            text.Margin = new Padding(0);
            text.ColumnCount = 1;
            text.RowCount = 2;
            text.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            text.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label title = Ui.Label("应用后居中到当前屏幕", 10F, Palette.Text, FontStyle.Bold);
            title.Font = bodyBoldFont;
            title.Anchor = AnchorStyles.Left;
            title.Margin = new Padding(0);
            title.Cursor = Cursors.Hand;

            centerHelp.AutoSize = false;
            centerHelp.Dock = DockStyle.Fill;
            centerHelp.TextAlign = ContentAlignment.TopLeft;
            centerHelp.Margin = new Padding(0, 2, 0, 0);
            centerHelp.ForeColor = Palette.Muted;
            centerHelp.Font = helperFont;
            centerHelp.Cursor = Cursors.Hand;

            EventHandler toggleByLabel = delegate
            {
                if (centerCheck.Enabled) centerCheck.Checked = !centerCheck.Checked;
            };
            title.Click += toggleByLabel;
            centerHelp.Click += toggleByLabel;
            text.Click += toggleByLabel;
            layout.Click += toggleByLabel;
            layout.Cursor = Cursors.Hand;
            text.Cursor = Cursors.Hand;
            title.MouseEnter += delegate { title.ForeColor = Palette.Accent; };
            title.MouseLeave += delegate { title.ForeColor = Palette.Text; };

            text.Controls.Add(title, 0, 0);
            text.Controls.Add(centerHelp, 0, 1);
            layout.Controls.Add(text, 1, 0);
            return layout;
        }

        private Control BuildFooter()
        {
            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Palette.Canvas;
            footer.Margin = new Padding(0);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.Margin = new Padding(0);
            layout.Padding = new Padding(20, 0, 20, 0);
            layout.ColumnCount = 2;
            layout.RowCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 344));

            TableLayoutPanel status = new TableLayoutPanel();
            status.Dock = DockStyle.Fill;
            status.BackColor = Color.Transparent;
            status.ColumnCount = 2;
            status.RowCount = 1;
            status.Margin = new Padding(0);
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            status.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            statusDot.Anchor = AnchorStyles.Left;
            statusDot.Margin = new Padding(2, 0, 0, 0);
            statusDot.Size = new Size(12, 22);
            statusText.AutoSize = false;
            statusText.Dock = DockStyle.Fill;
            statusText.TextAlign = ContentAlignment.MiddleLeft;
            statusText.AutoEllipsis = true;
            statusText.Font = bodyFont;
            statusText.Margin = new Padding(0);
            status.Controls.Add(statusDot, 0, 0);
            status.Controls.Add(statusText, 1, 0);
            layout.Controls.Add(status, 0, 0);

            TableLayoutPanel actions = new TableLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.BackColor = Color.Transparent;
            actions.ColumnCount = 3;
            actions.RowCount = 1;
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            actions.Margin = new Padding(0);
            centerButton.Text = "仅居中";
            centerButton.Dock = DockStyle.Fill;
            centerButton.Margin = new Padding(0, 14, 0, 14);
            applyButton.Dock = DockStyle.Fill;
            applyButton.Margin = new Padding(0, 14, 0, 14);
            actions.Controls.Add(centerButton, 0, 0);
            actions.Controls.Add(applyButton, 2, 0);
            layout.Controls.Add(actions, 1, 0);
            footer.Controls.Add(layout);
            return footer;
        }

        private void DrawWindowItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= windowList.Items.Count) return;
            WindowItem item = windowList.Items[e.Index] as WindowItem;
            if (item == null) return;

            // 每次整行绘制先按列表底色铺满整个 e.Bounds，彻底消除缩放/最大化时旧胶囊与旧边框残影。
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush baseBrush = new SolidBrush(Palette.Card))
                e.Graphics.FillRectangle(baseBrush, e.Bounds);

            RowTone tone = GetRowTone(e.Index);
            bool isSelected = windowList.SelectedIndex == e.Index;

            Rectangle row = e.Bounds;
            row.Inflate(-4, -3);

            Color fill = Palette.Blend(Palette.Card, Palette.RowHover, tone.Hover);
            fill = Palette.Blend(fill, Palette.AccentSoft, tone.Select);
            DrawKit.FillRound(e.Graphics, row, 10, fill);

            if (tone.Select > 0.01F)
            {
                // 左侧选中指示条随选中进度淡入
                Rectangle bar = new Rectangle(row.Left, row.Top + 15, 3, row.Height - 30);
                DrawKit.FillRound(e.Graphics, bar, 2, Color.FromArgb((int)(255 * tone.Select), Palette.Accent));
            }

            int iconSize = 32;
            Rectangle iconRect = new Rectangle(row.Left + 12, row.Top + (row.Height - iconSize) / 2, iconSize, iconSize);
            bool hasIcon = item.IconImage != null;
            if (!hasIcon)
            {
                Color boxFill = Palette.Blend(Palette.Soft, Palette.AccentSoft, tone.Select);
                DrawKit.FillRound(e.Graphics, iconRect, 9, boxFill);
                string letter = string.IsNullOrEmpty(item.Title) ? "?" : item.Title.Substring(0, 1).ToUpperInvariant();
                TextRenderer.DrawText(e.Graphics, letter, iconFallbackFont, iconRect,
                    Palette.Blend(Palette.Muted, Palette.Accent, tone.Select),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                e.Graphics.DrawImage(item.IconImage, iconRect.X + 2, iconRect.Y + 2, 28, 28);
            }

            int textLeft = iconRect.Right + 12;
            int sizeWidth = TextRenderer.MeasureText(item.SizeText, itemPillFont).Width + 4;
            int sizeLeft = row.Right - 14 - sizeWidth;
            Rectangle sizeRect = new Rectangle(sizeLeft, row.Top, sizeWidth, row.Height);
            TextRenderer.DrawText(e.Graphics, item.SizeText, itemPillFont, sizeRect,
                Palette.Blend(Palette.Muted, Palette.Text, tone.Select * 0.7F),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int textWidth = sizeLeft - textLeft - 12;
            if (textWidth < 40) textWidth = 40;
            TextRenderer.DrawText(e.Graphics, item.Title, itemTitleFont,
                new Rectangle(textLeft, row.Top + 9, textWidth, 20),
                Palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, item.ProcessName, itemSubFont,
                new Rectangle(textLeft, row.Top + 30, textWidth, 18), Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // 键盘焦点虚线框：仅键盘导航时可见
            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus && windowList.Focused)
                DrawKit.StrokeRound(e.Graphics, row, 10, Palette.FocusRing, 1F);
        }

        private RowTone GetRowTone(int index)
        {
            RowTone tone;
            if (!rowTones.TryGetValue(index, out tone))
            {
                tone = new RowTone();
                tone.Hover = index == hoverRowIndex ? 1F : 0F;
                tone.Select = windowList.SelectedIndex == index ? 1F : 0F;
                rowTones[index] = tone;
            }
            return tone;
        }

        private void KickListAnimation()
        {
            if (!MotionSettings.AnimationsEnabled() || !IsHandleCreated)
            {
                rowTones.Clear();
                windowList.Invalidate();
                return;
            }
            AnimationClock.Shared.Register(windowList, OnListAnimTick);
        }

        private void OnListAnimTick(int deltaMs)
        {
            bool active = false;
            List<int> changedRows = new List<int>();
            HashSet<int> keep = new HashSet<int>();
            foreach (KeyValuePair<int, RowTone> pair in rowTones)
                keep.Add(pair.Key);
            for (int i = 0; i < windowList.Items.Count; i++) keep.Add(i);
            keep.Add(hoverRowIndex);

            foreach (int index in keep)
            {
                if (index < -1 || index >= windowList.Items.Count) continue;
                RowTone tone = GetRowTone(index);
                float beforeHover = tone.Hover;
                float beforeSelect = tone.Select;
                float targetHover = index == hoverRowIndex ? 1F : 0F;
                float targetSelect = index == windowList.SelectedIndex ? 1F : 0F;
                tone.Hover = MotionMath.Advance(tone.Hover, targetHover, deltaMs, 130);
                tone.Select = MotionMath.Advance(tone.Select, targetSelect, deltaMs, 150);
                if (Math.Abs(tone.Hover - beforeHover) > 0.0001F || Math.Abs(tone.Select - beforeSelect) > 0.0001F)
                    changedRows.Add(index);
                if (MotionMath.IsRunning(tone.Hover, targetHover) || MotionMath.IsRunning(tone.Select, targetSelect))
                    active = true;
            }
            // 只刷发生变化的行，绝不再触发整列表重绘
            foreach (int index in changedRows) windowList.InvalidateRow(index);
            if (!active)
                AnimationClock.Shared.Unregister(windowList);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (windowList != null)
            {
                int target = ScaleRowHeight();
                if (windowList.ItemHeight != target) windowList.ItemHeight = target;
                rowTones.Clear();
                windowList.Invalidate(true);
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_SIZING = 0x0214;
            const int WM_EXITSIZEMOVE = 0x0232;
            const int WM_WINDOWPOSCHANGED = 0x0047;
            if (m.Msg == SingleInstanceProtocol.ShowMainWindowMessage)
            {
                ShowMainWindowFromTray();
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == WM_SIZING || m.Msg == WM_EXITSIZEMOVE || m.Msg == WM_WINDOWPOSCHANGED)
            {
                if (windowList != null && windowList.IsHandleCreated)
                    windowList.Invalidate(true);
            }
        }

        private void RefreshWindows(bool announce)
        {
            IntPtr previous = selectedHandle;
            IList<WindowSnapshot> snapshots = windowService.EnumerateWindows(Handle);
            List<WindowItem> items = new List<WindowItem>();
            foreach (WindowSnapshot snapshot in snapshots)
                items.Add(new WindowItem(snapshot, iconSource));
            // 预填充图标缓存，避免绘制时重复查找
            foreach (WindowItem item in items) { Image unused = item.IconImage; }
            windowList.BeginUpdate();
            try
            {
                windowList.ClearItems();
                foreach (WindowItem item in items) windowList.AddItem(item);
            }
            finally { windowList.EndUpdate(); }
            rowTones.Clear();
            hoverRowIndex = -1;
            countLabel.Text = items.Count + " 个窗口";

            int restored = -1;
            for (int i = 0; i < windowList.Items.Count; i++)
            {
                WindowItem item = windowList.Items[i] as WindowItem;
                if (item != null && item.Handle == previous) { restored = i; break; }
            }
            bool hadSelection = previous != IntPtr.Zero;
            if (restored >= 0)
            {
                windowList.SelectedIndex = restored;
                windowList.Invalidate();
            }
            else if (windowList.SelectedIndex >= 0)
            {
                windowList.ClearSelected();
            }

            if (hadSelection && restored < 0)
            {
                selectedHandle = IntPtr.Zero;
                SetStatus("之前选择的窗口已关闭，已刷新列表", true);
            }
            else if (announce)
            {
                OnSelectionChanged(false);
                SetStatus(restored >= 0
                    ? "列表已刷新 · 保留所选窗口 · " + items.Count + " 个"
                    : "列表已刷新 · " + items.Count + " 个可调整窗口", false);
            }
            else if (restored < 0)
            {
                OnSelectionChanged(false);
            }
            windowList.Invalidate();
        }

        private void OnSelectionChanged()
        {
            OnSelectionChanged(true);
        }

        private void OnSelectionChanged(bool overwriteStatus)
        {
            if (replacingSnapshot) return;
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null)
            {
                selectedHandle = IntPtr.Zero;
                SetSelected(false);
                SetStatus("请选择一个窗口开始", false);
                KickListAnimation();
                return;
            }
            if (!windowService.IsWindowUsable(item.Handle))
            {
                selectedHandle = IntPtr.Zero;
                RefreshWindows(true);
                return;
            }
            selectedHandle = item.Handle;
            Rectangle bounds = windowService.WindowBounds(item.Handle);
            updatingInputs = true;
            widthInput.Text = Math.Max(1, Math.Min(10000, bounds.Width)).ToString();
            heightInput.Text = Math.Max(1, Math.Min(10000, bounds.Height)).ToString();
            updatingInputs = false;
            SetSelected(true);
            if (overwriteStatus)
                SetStatus("已选择 " + item.Title, false);
            else
                ApplyResolvedState();
            KickListAnimation();
        }

        private void SetSelected(bool selected)
        {
            widthInput.Enabled = selected;
            heightInput.Enabled = selected;
            centerCheck.Enabled = selected;
            centerButton.Enabled = selected;
            foreach (PresetButton chip in presetButtons) chip.Enabled = selected;
        }

        private void OnInputTextChanged()
        {
            if (updatingInputs) return;
            int w, h;
            bool valid = TryReadDimensions(widthInput.Text, heightInput.Text, out w, out h);
            // 手动输入时：旧的成功类消息立即作废；若上次是动作错误且输入恢复合法，动作错误也一并清除。
            if (valid || actionIsError || string.IsNullOrEmpty(actionMessage))
            {
                actionMessage = "";
                actionIsError = false;
            }
            ApplyResolvedState();
        }

        private void SetStatus(string text, bool error)
        {
            actionMessage = text ?? "";
            actionIsError = error;
            ApplyResolvedState();
        }

        private void ApplyResolvedState()
        {
            WindowItem item = windowList.SelectedItem as WindowItem;
            bool hasSelection = item != null && selectedHandle != IntPtr.Zero &&
                windowService.WindowExists(selectedHandle);
            SetSelected(hasSelection);

            Rectangle area = hasSelection
                ? windowService.WorkArea(selectedHandle)
                : new Rectangle(0, 0, 1920, 1080);
            Rectangle currentBounds = hasSelection
                ? windowService.WindowBounds(selectedHandle)
                : Rectangle.Empty;
            UiSnapshot snap = UiStateLogic.Resolve(
                hasSelection, widthInput.Text, heightInput.Text, area.Width, area.Height,
                centerCheck.Checked, actionMessage, actionIsError);

            int targetWidth;
            int targetHeight;
            bool validInput = TryReadDimensions(widthInput.Text, heightInput.Text,
                out targetWidth, out targetHeight);
            Rectangle targetBounds = hasSelection && validInput
                ? WindowGeometry.TargetRect(area, currentBounds, targetWidth, targetHeight,
                    centerCheck.Checked)
                : Rectangle.Empty;
            resizePreview.SetState(hasSelection, area, currentBounds, validInput, targetBounds,
                centerCheck.Checked, snap.Oversize);

            centerHelp.Text = snap.CenterHelpText;
            applyButton.Text = snap.ApplyText;
            applyButton.Enabled = snap.CanApply;

            foreach (PresetButton chip in presetButtons)
            {
                Size preset = (Size)chip.Tag;
                chip.Active = hasSelection && validInput &&
                    preset.Width == targetWidth && preset.Height == targetHeight;
            }

            statusText.Text = snap.StatusText;
            statusText.ForeColor = snap.StatusColor;
            statusDot.DotColor = snap.StatusDotColor;
        }

        private static bool TryReadDimensions(string widthText, string heightText, out int width, out int height)
        {
            width = 0;
            height = 0;
            return DimensionRules.TryParse(widthText, out width) &&
                   DimensionRules.TryParse(heightText, out height);
        }

        private bool TryReadDimensions(out int width, out int height)
        {
            return TryReadDimensions(widthInput.Text, heightInput.Text, out width, out height);
        }



        private void ApplyResolution()
        {
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null || !windowService.IsWindowUsable(item.Handle))
            {
                RefreshWindows(true);
                SetStatus("所选窗口已关闭或无响应，请重新选择", true);
                return;
            }
            int width;
            int height;
            if (!TryReadDimensions(out width, out height))
            {
                SetStatus("宽度和高度需为 1–10000 之间的整数", true);
                return;
            }
            WindowActionOutcome outcome = windowService.ApplyResolution(
                item.Handle, width, height, centerCheck.Checked);
            if (outcome.Status != WindowActionStatus.Success)
            {
                if (outcome.Status == WindowActionStatus.WindowUnavailable)
                {
                    RefreshWindows(true);
                    SetStatus("所选窗口已关闭或无响应，请重新选择", true);
                }
                else
                {
                    SetStatus(outcome.Status == WindowActionStatus.PermissionDenied
                        ? "无法调整该受保护窗口：系统拒绝了操作"
                        : "调整失败，请刷新列表后重试，或检查目标窗口是否受保护", true);
                }
                return;
            }
            Rectangle after = outcome.BoundsAfter;
            updatingInputs = true;
            widthInput.Text = after.Width.ToString();
            heightInput.Text = after.Height.ToString();
            updatingInputs = false;
            // 更新列表项快照，让左侧尺寸胶囊立刻反映新尺寸
            ReplaceWindowItemSnapshot(item.Handle, after);
            SetStatus("已将 " + ShortTitle(item.Title) + " 调整为 " + after.Width + " × " + after.Height +
                (centerCheck.Checked ? "，并居中" : ""), false);
        }

        private static string ShortTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return title;
            return title.Length <= 18 ? title : title.Substring(0, 18) + "…";
        }

        private bool replacingSnapshot;

        private void ReplaceWindowItemSnapshot(IntPtr handle, Rectangle after)
        {
            for (int i = 0; i < windowList.Items.Count; i++)
            {
                WindowItem old = windowList.Items[i] as WindowItem;
                if (old != null && old.Handle == handle)
                {
                    WindowSnapshot snapshot = new WindowSnapshot(old.Handle, old.Title,
                        old.ProcessName, after.Width, after.Height, old.ExecutablePath);
                    WindowItem fresh = new WindowItem(snapshot, iconSource);
                    int selected = windowList.SelectedIndex;
                    replacingSnapshot = true;
                    windowList.ReplaceItem(i, fresh);
                    if (selected >= 0 && selected < windowList.Items.Count) windowList.SelectedIndex = selected;
                    windowList.InvalidateRow(i);
                    replacingSnapshot = false;
                    break;
                }
            }
        }

        private void CenterOnly()
        {
            WindowItem item = windowList.SelectedItem as WindowItem;
            if (item == null) return;
            if (!windowService.IsWindowUsable(item.Handle))
            {
                RefreshWindows(true);
                SetStatus("所选窗口已关闭或无响应，请重新选择", true);
                return;
            }
            WindowActionOutcome outcome = windowService.CenterWindow(item.Handle);
            if (outcome.Status != WindowActionStatus.Success)
            {
                if (outcome.Status == WindowActionStatus.WindowUnavailable)
                {
                    RefreshWindows(true);
                    SetStatus("所选窗口已关闭或无响应，请重新选择", true);
                }
                else
                {
                    SetStatus(outcome.Status == WindowActionStatus.PermissionDenied
                        ? "无法调整该受保护窗口：系统拒绝了操作"
                        : "居中失败，请刷新列表后重试，或检查目标窗口是否受保护", true);
                }
                return;
            }
            SetStatus("已将 " + ShortTitle(item.Title) + " 居中，尺寸保持不变", false);
        }

        private void InitializeTray()
        {
            trayMenu = new ContextMenuStrip();
            ToolStripMenuItem showItem = new ToolStripMenuItem("显示主界面");
            showItem.Click += delegate { ShowMainWindowFromTray(); };
            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { ExitApplication(); };
            trayMenu.Items.Add(showItem);
            trayMenu.Items.Add(exitItem);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = Icon != null ? Icon : SystemIcons.Application;
            trayIcon.Text = SingleInstanceProtocol.MainWindowTitle;
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.DoubleClick += delegate { ShowMainWindowFromTray(); };
            trayIcon.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowMainWindowFromTray();
            };
            trayIcon.Visible = true;
        }

        private void ShowMainWindowFromTray()
        {
            if (IsDisposed) return;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void HideToTray()
        {
            if (hotKeyRecording) CancelHotKeyRecording();
            Hide();
            if (!preferences.TrayHintShown)
            {
                try { preferences.MarkTrayHintShown(); }
                catch { }
                ShowTrayBalloon("窗口分辨率助手仍在后台运行",
                    "点关闭后程序已收起到托盘，快捷键持续有效。右键托盘图标可选择“退出”。",
                    ToolTipIcon.Info);
            }
        }

        private void ExitApplication()
        {
            exitingApplication = true;
            Close();
        }

        private void ShowTrayBalloon(string title, string text, ToolTipIcon icon)
        {
            if (trayIcon == null) return;
            try { trayIcon.ShowBalloonTip(5000, title, text, icon); }
            catch { }
        }

        private void RestoreActiveHotKey(bool notifyOnFailure)
        {
            hotKeyEffective = false;
            if (!activeHotKey.HasValue) return;
            HotKeyRegistrationStatus status = globalHotKey.Register(activeHotKey.Value);
            hotKeyEffective = status == HotKeyRegistrationStatus.Success;
            if (!hotKeyEffective && notifyOnFailure)
            {
                ShowTrayBalloon("快捷键未生效",
                    "快捷键 " + activeHotKey.Value.Display + (status == HotKeyRegistrationStatus.Occupied
                        ? " 已被其他程序占用。点击顶栏的快捷键按钮可重新设置。"
                        : " 暂时无法注册，可能被系统或其他程序占用。点击顶栏的快捷键按钮可重新设置。"),
                    ToolTipIcon.Warning);
            }
        }

        private void UpdateHotKeyButton()
        {
            string text;
            if (hotKeyRecording) text = "请按新组合键…（Esc 取消）";
            else if (!activeHotKey.HasValue) text = "快捷键 未设置";
            else if (hotKeyEffective) text = "快捷键 " + activeHotKey.Value.Display;
            else text = "快捷键 " + activeHotKey.Value.Display + "（未生效）";

            hotKeyButton.Text = text;
            hotKeyButton.AccessibleName = hotKeyRecording
                ? "正在录制快捷键，按 Esc 取消"
                : "设置全局快捷键，当前" + (activeHotKey.HasValue ? activeHotKey.Value.Display : "未设置");
            Size textSize = TextRenderer.MeasureText(text, hotKeyButton.Font, new Size(2000, 200),
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            hotKeyButton.Size = new Size(Math.Max(96, textSize.Width + 28), 30);
            clearHotKeyButton.Visible = hotKeyRecording;
            hotKeyButton.Invalidate();
        }

        private void StartHotKeyRecording()
        {
            if (hotKeyRecording || exitingApplication) return;
            if (hotKeyEffective) globalHotKey.Unregister();
            hotKeyEffective = false;
            if (!globalHotKey.BeginCapture())
            {
                RestoreActiveHotKey(true);
                UpdateHotKeyButton();
                SetStatus("无法开始录制快捷键，请稍后重试", true);
                return;
            }
            hotKeyRecording = true;
            UpdateHotKeyButton();
            hotKeyButton.Focus();
            SetStatus("请按下新的快捷键组合：至少包含 Ctrl、Alt 或 Win 之一；按 Esc 取消", false);
        }

        private void CancelHotKeyRecording()
        {
            if (!hotKeyRecording) return;
            globalHotKey.EndCapture();
            hotKeyRecording = false;
            RestoreActiveHotKey(true);
            UpdateHotKeyButton();
            SetStatus("已取消修改快捷键", false);
        }

        private void RestartHotKeyCapture()
        {
            if (!globalHotKey.BeginCapture())
            {
                hotKeyRecording = false;
                RestoreActiveHotKey(true);
                UpdateHotKeyButton();
                SetStatus("无法继续录制快捷键，已保留原设置", true);
            }
        }

        private void OnHotKeyCaptureCompleted(object sender, HotKeyCaptureEventArgs e)
        {
            if (!hotKeyRecording) return;
            if (e.Cancelled)
            {
                CancelHotKeyRecording();
                return;
            }
            HotKeyGesture gesture;
            if (!HotKeyGesture.TryCreate(e.Modifiers, e.KeyCode, out gesture))
            {
                SetStatus("快捷键需至少包含 Ctrl、Alt 或 Win 之一，并加一个普通键（A–Z、0–9、F1–F24、方向键等）；按 Esc 取消", true);
                RestartHotKeyCapture();
                return;
            }
            HotKeyRegistrationStatus status = globalHotKey.Register(gesture);
            if (status != HotKeyRegistrationStatus.Success)
            {
                SetStatus(status == HotKeyRegistrationStatus.Occupied
                    ? "快捷键 " + gesture.Display + " 已被其他程序占用，请换一个组合；按 Esc 保留原设置"
                    : "快捷键 " + gesture.Display + " 无法注册，请换一个组合；按 Esc 保留原设置", true);
                RestartHotKeyCapture();
                return;
            }
            hotKeyRecording = false;
            activeHotKey = gesture;
            hotKeyEffective = true;
            UpdateHotKeyButton();
            try
            {
                preferences.SetCenterHotKey(gesture);
                SetStatus("快捷键已设为 " + gesture.Display + "，收起窗口后仍可使用", false);
            }
            catch (Exception ex)
            {
                SetStatus("快捷键已设为 " + gesture.Display + "，但未能保存设置，下次启动需重新设置：" + ex.Message, true);
            }
        }

        private void ClearHotKey()
        {
            if (!hotKeyRecording) return;
            globalHotKey.EndCapture();
            hotKeyRecording = false;
            activeHotKey = null;
            hotKeyEffective = false;
            UpdateHotKeyButton();
            try
            {
                preferences.SetCenterHotKey(null);
                SetStatus("已清除快捷键，按键不再生效；可随时点击顶栏重新设置", false);
            }
            catch (Exception ex)
            {
                SetStatus("本次会话已清除快捷键，但未能保存设置，下次启动仍会沿用原快捷键：" + ex.Message, true);
            }
        }

        private void OnGlobalHotKeyPressed(object sender, EventArgs e)
        {
            if (hotKeyRecording || exitingApplication) return;
            ForegroundCenterOutcome outcome = windowService.CenterForegroundWindow(Handle);
            ApplyForegroundCenterOutcome(outcome);
        }

        private void ApplyForegroundCenterOutcome(ForegroundCenterOutcome outcome)
        {
            if (outcome.Status == ForegroundCenterStatus.Success)
            {
                IntPtr target = outcome.TargetWindow;
                Rectangle after = outcome.BoundsAfter;
                bool wasSelected = selectedHandle != IntPtr.Zero && selectedHandle == target;
                ReplaceWindowItemSnapshot(target, after);
                if (wasSelected)
                {
                    updatingInputs = true;
                    widthInput.Text = Math.Max(1, Math.Min(10000, after.Width)).ToString();
                    heightInput.Text = Math.Max(1, Math.Min(10000, after.Height)).ToString();
                    updatingInputs = false;
                }
                string title = ShortTitle(windowService.WindowTitle(target));
                if (string.IsNullOrEmpty(title)) title = "前台窗口";
                SetStatus("已将 " + title + " 居中", false);
                return;
            }
            string message = ForegroundCenterMessage(outcome.Status);
            SetStatus(message, true);
            ShowTrayBalloon("快捷键未执行", message, ToolTipIcon.Warning);
        }

        private static string ForegroundCenterMessage(ForegroundCenterStatus status)
        {
            switch (status)
            {
                case ForegroundCenterStatus.OwnWindow:
                    return "当前前台是本工具，未执行居中。请先切换到要居中的窗口再按快捷键。";
                case ForegroundCenterStatus.SystemShell:
                    return "当前前台是桌面、任务栏或开始菜单等系统界面，只对普通应用窗口生效。";
                case ForegroundCenterStatus.NotAppWindow:
                    return "当前前台不是可调整的应用窗口（例如无标题的系统弹层或工具窗口），未执行居中。";
                case ForegroundCenterStatus.WindowUnavailable:
                    return "前台窗口已关闭或无响应，未执行居中。";
                case ForegroundCenterStatus.PermissionDenied:
                    return "无法调整该受保护窗口：系统拒绝了操作。";
                case ForegroundCenterStatus.MoveFailed:
                    return "居中失败，请稍后重试或检查目标窗口状态。";
                default:
                    return "没有找到可居中的前台窗口，未执行居中。";
            }
        }

        private void ReleaseTrayAndHotKey()
        {
            if (resourcesReleased) return;
            resourcesReleased = true;
            if (globalHotKey != null)
            {
                globalHotKey.Pressed -= OnGlobalHotKeyPressed;
                globalHotKey.CaptureCompleted -= OnHotKeyCaptureCompleted;
                try { globalHotKey.Unregister(); }
                catch { }
                try { globalHotKey.EndCapture(); }
                catch { }
                try { globalHotKey.Dispose(); }
                catch { }
            }
            if (trayIcon != null)
            {
                try { trayIcon.Visible = false; }
                catch { }
                try { trayIcon.Dispose(); }
                catch { }
                trayIcon = null;
            }
            if (trayMenu != null)
            {
                try { trayMenu.Dispose(); }
                catch { }
                trayMenu = null;
            }
        }

        private void CheckForUpdate()
        {
            if (checkingUpdate || updatingInProgress) return;
            checkingUpdate = true;
            updateButton.Enabled = false;
            updateButton.Glyph = "refresh";
            updateButton.SetSpinning(true);
            updateButton.Text = "检查中…";
            SetStatus("正在检查更新…", false);

            Thread worker = new Thread(delegate()
            {
                UpdateCheckResult result = null;
                string error = null;
                try { result = updateService.CheckForUpdate(); }
                catch (Exception ex) { error = ex.Message; }
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke(new Action(delegate { OnUpdateChecked(result, error); }));
                }
                catch (InvalidOperationException) { }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void OnUpdateChecked(UpdateCheckResult result, string error)
        {
            checkingUpdate = false;
            updateButton.SetSpinning(false);
            updateButton.Glyph = "download";
            updateButton.Enabled = !updatingInProgress;
            updateButton.Text = "检查更新";
            if (!string.IsNullOrEmpty(error))
            {
                SetStatus("检查更新失败：暂时无法连接 GitHub，或请求过于频繁，请稍后重试", true);
                return;
            }
            if (result == null || result.Status == UpdateCheckStatus.Unreadable ||
                string.IsNullOrEmpty(result.Tag))
            {
                SetStatus("检查更新失败：返回内容无法解析", true);
                return;
            }
            if (result.Status == UpdateCheckStatus.UpToDate)
            {
                SetStatus("当前已是最新版本 v" + BuildInfo.CurrentVersion, false);
                return;
            }
            if (result.Status == UpdateCheckStatus.NoPackage || result.Package == null)
            {
                SetStatus("发现 " + result.Tag + "，但未找到官方安装包，请稍后重试", true);
                return;
            }
            SetStatus("发现新版本 " + result.Tag, false);
            ShowUpdateDialog(result);
        }

        private void ShowUpdateDialog(UpdateCheckResult update)
        {
            string tag = update.Tag;
            string notes = update.Notes;
            using (Form dialog = new Form())
            {
                dialog.Text = "发现新版本 " + tag;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.ShowInTaskbar = false;
                dialog.BackColor = Palette.Card;
                dialog.ClientSize = new Size(480, 370);
                try { if (Icon != null) dialog.Icon = (Icon)Icon.Clone(); } catch { }

                Label head = Ui.Label("当前版本 v" + BuildInfo.CurrentVersion + "，发现新版本 " + tag, 11F, Palette.Text, FontStyle.Bold);
                head.Location = new Point(20, 18);
                head.MaximumSize = new Size(440, 0);
                head.AutoSize = true;
                dialog.Controls.Add(head);

                TextBox bodyBox = new TextBox();
                bodyBox.Multiline = true;
                bodyBox.ReadOnly = true;
                bodyBox.TabStop = false;
                bodyBox.ScrollBars = ScrollBars.Vertical;
                bodyBox.BorderStyle = BorderStyle.FixedSingle;
                bodyBox.BackColor = Palette.Soft;
                bodyBox.ForeColor = Palette.Secondary;
                bodyBox.Font = Ui.Font(9.5F);
                bodyBox.Location = new Point(20, 52);
                bodyBox.Size = new Size(440, 240);
                bodyBox.Text = string.IsNullOrWhiteSpace(notes) ? "本次更新包含界面与稳定性改进。" : notes.Trim();
                dialog.Controls.Add(bodyBox);

                Label hint = Ui.Label("软件内下载安装并重启（重启时系统会弹一次权限确认），全程无需打开浏览器。", 8.8F, Palette.Muted);
                hint.AutoSize = false;
                hint.Size = new Size(440, 22);
                hint.Location = new Point(20, 300);
                dialog.Controls.Add(hint);

                DialogResult choice = DialogResult.Cancel;
                ActionButton laterButton = new ActionButton(ButtonVisualKind.Secondary, "暂不更新");
                laterButton.Size = new Size(112, 36);
                laterButton.Location = new Point(232, 322);
                laterButton.Click += delegate { choice = DialogResult.Cancel; dialog.Close(); };
                dialog.Controls.Add(laterButton);

                ActionButton nowButton = new ActionButton(ButtonVisualKind.Primary, "立即更新");
                nowButton.Size = new Size(112, 36);
                nowButton.Location = new Point(348, 322);
                nowButton.Click += delegate { choice = DialogResult.OK; dialog.Close(); };
                dialog.Controls.Add(nowButton);

                dialog.KeyPreview = true;
                dialog.KeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.KeyCode == Keys.Escape) { choice = DialogResult.Cancel; dialog.Close(); e.SuppressKeyPress = true; }
                    else if (e.KeyCode == Keys.Enter && !(ActiveControl is TextBox)) { choice = DialogResult.OK; dialog.Close(); e.SuppressKeyPress = true; }
                };
                nowButton.Focus();

                dialog.ShowDialog(this);
                if (choice == DialogResult.OK)
                    StartInAppUpdate(update);
            }
        }

        private volatile bool updatingInProgress;

        private void StartInAppUpdate(UpdateCheckResult update)
        {
            if (updatingInProgress) return;

            updatingInProgress = true;
            updateButton.Enabled = false;
            updateButton.Glyph = "refresh";
            updateButton.SetSpinning(true);
            updateButton.Text = "下载中…";
            applyButton.Enabled = false;
            centerButton.Enabled = false;
            foreach (PresetButton chip in presetButtons) chip.Enabled = false;
            SetStatus("正在下载 " + update.Tag + " 安装包（0%）…", false);

            Thread worker = new Thread(delegate()
            {
                string installerPath = null;
                string error = null;
                try
                {
                    UpdateDownloadResult result = updateService.DownloadAndVerify(update,
                        delegate(long received, long total)
                        {
                            int pct = total > 0 ? (int)(received * 100L / total) : 0;
                            string text = pct >= 100 ? "下载完成，正在校验文件…" : ("正在下载更新… " + pct + "%");
                            try
                            {
                                if (IsHandleCreated && !IsDisposed)
                                    BeginInvoke(new Action(delegate { if (updatingInProgress) SetStatus(text, false); }));
                            }
                            catch (InvalidOperationException) { }
                        });
                    if (result.Success) installerPath = result.InstallerPath;
                    else error = result.ErrorMessage;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                try
                {
                    if (!IsHandleCreated || IsDisposed) return;
                    BeginInvoke(new Action(delegate { FinishInAppDownload(installerPath, update.Tag, error); }));
                }
                catch (InvalidOperationException) { }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void FinishInAppDownload(string installerPath, string tag, string error)
        {
            if (!string.IsNullOrEmpty(error))
            {
                updatingInProgress = false;
                updateButton.SetSpinning(false);
                updateButton.Glyph = "download";
                updateButton.Enabled = true;
                updateButton.Text = "检查更新";
                SetStatus("自动更新未完成：" + ShortTitle(error), true);
                DialogResult retry = MessageBox.Show(this,
                    "自动下载未完成，当前软件仍可正常使用。\r\n\r\n原因：" + error + "\r\n\r\n是否重新下载？",
                    "更新未完成", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
                if (retry == DialogResult.Retry)
                    CheckForUpdate();
                return;
            }

            // 下载与 SHA-256 校验均通过：交给更新业务入口启动独立安装引导。
            SetStatus("校验通过，正在安装 " + tag + " 并重启…", false);
            FormsApplication.DoEvents();

            try
            {
                updateService.StartInstall(installerPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法启动安装程序：" + ex.Message, "更新未完成",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                updatingInProgress = false;
                updateButton.SetSpinning(false);
                updateButton.Enabled = true;
                updateButton.Text = "检查更新";
                return;
            }

            updatingInProgress = false;
            exitingApplication = true;
            Close();
        }
    }

}
