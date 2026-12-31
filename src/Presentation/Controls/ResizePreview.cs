using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowResizer.Presentation.Controls
{
    internal sealed class ResizePreview : Control
    {
        private readonly Font headerFont;
        private readonly Font captionFont;
        private bool hasSelection;
        private bool inputValid;
        private bool centerAfterResize;
        private bool oversize;
        private Rectangle workArea;
        private Rectangle currentBounds;
        private Rectangle targetBounds;
        private Rectangle targetRelative;
        private RectangleF fromTargetRelative;
        private RectangleF toTargetRelative;
        private float morphProgress = 1F;
        private bool morphing;

        public ResizePreview()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Palette.PreviewBg;
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "目标窗口预览";
            AccessibleDescription = "尚未选择窗口";
            headerFont = Ui.Font(9.25F, FontStyle.Bold);
            captionFont = Ui.Font(9F);
        }

        public void SetState(bool hasSelection, Rectangle workArea, Rectangle currentBounds,
            bool inputValid, Rectangle targetBounds, bool centerAfterResize, bool oversize)
        {
            Rectangle nextTargetRelative = inputValid
                ? RelativeTo(targetBounds, workArea)
                : Rectangle.Empty;
            bool sameContext = this.hasSelection && hasSelection && this.inputValid && inputValid &&
                this.workArea == workArea && this.currentBounds == currentBounds;
            if (sameContext && nextTargetRelative != targetRelative && Visible &&
                MotionSettings.AnimationsEnabled())
            {
                fromTargetRelative = CurrentVisualTarget();
                toTargetRelative = new RectangleF(nextTargetRelative.X, nextTargetRelative.Y,
                    nextTargetRelative.Width, nextTargetRelative.Height);
                morphProgress = 0F;
                morphing = true;
                AnimationClock.Shared.Register(this, OnMorphTick);
            }
            else
            {
                morphing = false;
                morphProgress = 1F;
                AnimationClock.Shared.Unregister(this);
            }

            this.hasSelection = hasSelection;
            this.workArea = workArea;
            this.currentBounds = currentBounds;
            this.inputValid = inputValid;
            this.targetBounds = targetBounds;
            targetRelative = nextTargetRelative;
            this.centerAfterResize = centerAfterResize;
            this.oversize = oversize;
            AccessibleDescription = !hasSelection
                ? "尚未选择窗口"
                : (inputValid
                    ? "当前窗口 " + currentBounds.Width + " × " + currentBounds.Height +
                      "，目标 " + targetBounds.Width + " × " + targetBounds.Height +
                      (oversize ? "，超出工作区" : "")
                    : "等待输入有效尺寸");
            Invalidate();
        }

        private RectangleF CurrentVisualTarget()
        {
            if (!morphing) return new RectangleF(targetRelative.X, targetRelative.Y,
                targetRelative.Width, targetRelative.Height);
            return new RectangleF(
                fromTargetRelative.X + (toTargetRelative.X - fromTargetRelative.X) * morphProgress,
                fromTargetRelative.Y + (toTargetRelative.Y - fromTargetRelative.Y) * morphProgress,
                fromTargetRelative.Width + (toTargetRelative.Width - fromTargetRelative.Width) * morphProgress,
                fromTargetRelative.Height + (toTargetRelative.Height - fromTargetRelative.Height) * morphProgress);
        }

        private void OnMorphTick(int deltaMs)
        {
            if (!morphing)
            {
                AnimationClock.Shared.Unregister(this);
                return;
            }
            morphProgress = MotionMath.Advance(morphProgress, 1F, deltaMs, 190);
            Invalidate();
            if (!MotionMath.IsRunning(morphProgress, 1F))
            {
                morphProgress = 1F;
                morphing = false;
                AnimationClock.Shared.Unregister(this);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Ui.EffectiveBackColor(Parent) : Palette.Card;
            using (SolidBrush brush = new SolidBrush(outer))
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
            DrawKit.FillRound(pevent.Graphics, new Rectangle(0, 0, Width - 1, Height - 1),
                12, Palette.PreviewBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF viewport = new RectangleF(18, 38, Width - 36, Height - 68);
            if (viewport.Width <= 0 || viewport.Height <= 0) return;

            if (!hasSelection)
            {
                DrawEmptyState(g, viewport);
                return;
            }

            TextRenderer.DrawText(g, "屏幕工作区  " + workArea.Width + " × " + workArea.Height,
                headerFont, new Point(18, 13), Palette.PreviewText,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            RectangleF world = new RectangleF(0, 0, Math.Max(1, workArea.Width),
                Math.Max(1, workArea.Height));
            Rectangle currentRelative = RelativeTo(currentBounds, workArea);
            RectangleF currentRelativeF = new RectangleF(currentRelative.X, currentRelative.Y,
                currentRelative.Width, currentRelative.Height);
            RectangleF targetVisual = CurrentVisualTarget();
            RectangleF contentBounds = world;
            if (currentBounds.Width > 0 && currentBounds.Height > 0)
                contentBounds = RectangleF.Union(contentBounds, currentRelativeF);
            if (inputValid && targetBounds.Width > 0 && targetBounds.Height > 0)
                contentBounds = RectangleF.Union(contentBounds, targetVisual);

            float scale = Math.Min(viewport.Width / contentBounds.Width,
                viewport.Height / contentBounds.Height);
            float usedWidth = contentBounds.Width * scale;
            float usedHeight = contentBounds.Height * scale;
            float originX = viewport.Left + (viewport.Width - usedWidth) / 2F -
                contentBounds.Left * scale;
            float originY = viewport.Top + (viewport.Height - usedHeight) / 2F -
                contentBounds.Top * scale;

            Rectangle areaPx = Map(world, originX, originY, scale);
            DrawKit.FillRound(g, areaPx, 6, Palette.PreviewSurface);
            DrawKit.StrokeRound(g, areaPx, 6, Palette.PreviewLine, 1F);
            DrawGrid(g, areaPx);

            if (centerAfterResize)
            {
                using (Pen centerPen = new Pen(Color.FromArgb(115, Palette.PreviewTarget), 1F))
                {
                    centerPen.DashStyle = DashStyle.Dash;
                    float cx = areaPx.Left + areaPx.Width / 2F;
                    float cy = areaPx.Top + areaPx.Height / 2F;
                    g.DrawLine(centerPen, cx, areaPx.Top, cx, areaPx.Bottom);
                    g.DrawLine(centerPen, areaPx.Left, cy, areaPx.Right, cy);
                }
            }

            if (currentBounds.Width > 0 && currentBounds.Height > 0)
            {
                Rectangle currentPx = Map(currentRelativeF, originX, originY, scale);
                using (Pen currentPen = new Pen(Palette.PreviewCurrent, 1.4F))
                {
                    currentPen.DashStyle = DashStyle.Dash;
                    g.DrawRectangle(currentPen, currentPx.X, currentPx.Y,
                        currentPx.Width, currentPx.Height);
                }
            }

            if (inputValid && targetBounds.Width > 0 && targetBounds.Height > 0)
            {
                Rectangle targetPx = Map(targetVisual, originX, originY, scale);
                Color fill = oversize ? Palette.PreviewWarningFill : Palette.PreviewTargetFill;
                Color stroke = oversize ? Palette.PreviewWarning : Palette.PreviewTarget;
                using (SolidBrush brush = new SolidBrush(fill))
                    g.FillRectangle(brush, targetPx);
                using (Pen pen = new Pen(stroke, 2F))
                    g.DrawRectangle(pen, targetPx.X, targetPx.Y, targetPx.Width, targetPx.Height);
            }

            DrawLegend(g, currentBounds, inputValid ? targetBounds : Rectangle.Empty);
        }

        private static Rectangle RelativeTo(Rectangle bounds, Rectangle area)
        {
            return new Rectangle(bounds.Left - area.Left, bounds.Top - area.Top,
                bounds.Width, bounds.Height);
        }

        private static Rectangle Map(RectangleF value, float originX, float originY, float scale)
        {
            return new Rectangle(
                (int)Math.Round(originX + value.Left * scale),
                (int)Math.Round(originY + value.Top * scale),
                Math.Max(1, (int)Math.Round(value.Width * scale)),
                Math.Max(1, (int)Math.Round(value.Height * scale)));
        }

        private static void DrawGrid(Graphics g, Rectangle areaPx)
        {
            using (GraphicsPath clip = DrawKit.RoundRect(areaPx, 6))
            {
                GraphicsState state = g.Save();
                try
                {
                    g.SetClip(clip);
                    using (Pen grid = new Pen(Palette.PreviewGrid, 1F))
                    {
                        grid.DashStyle = DashStyle.Dot;
                        for (int i = 1; i < 4; i++)
                        {
                            int x = areaPx.Left + areaPx.Width * i / 4;
                            g.DrawLine(grid, x, areaPx.Top, x, areaPx.Bottom);
                        }
                        for (int i = 1; i < 3; i++)
                        {
                            int y = areaPx.Top + areaPx.Height * i / 3;
                            g.DrawLine(grid, areaPx.Left, y, areaPx.Right, y);
                        }
                    }
                }
                finally { g.Restore(state); }
            }
        }

        private void DrawLegend(Graphics g, Rectangle current, Rectangle target)
        {
            int y = Height - 27;
            int x = 18;
            if (current.Width > 0 && current.Height > 0)
            {
                using (Pen pen = new Pen(Palette.PreviewCurrent, 1.3F))
                {
                    pen.DashStyle = DashStyle.Dash;
                    g.DrawLine(pen, x, y + 9, x + 16, y + 9);
                }
                x += 22;
                string currentText = "当前 " + current.Width + " × " + current.Height;
                TextRenderer.DrawText(g, currentText, captionFont, new Point(x, y),
                    Palette.PreviewMuted, TextFormatFlags.NoPrefix);
                x += TextRenderer.MeasureText(currentText, captionFont).Width + 18;
            }

            if (target.Width > 0 && target.Height > 0)
            {
                Color color = oversize ? Palette.PreviewWarning : Palette.PreviewTarget;
                Rectangle swatch = new Rectangle(x, y + 3, 12, 12);
                using (SolidBrush brush = new SolidBrush(oversize
                    ? Palette.PreviewWarningFill : Palette.PreviewTargetFill))
                    g.FillRectangle(brush, swatch);
                using (Pen pen = new Pen(color, 1.5F))
                    g.DrawRectangle(pen, swatch);
                x += 20;
                string targetText = "目标 " + target.Width + " × " + target.Height +
                    (oversize ? "  ·  超出工作区" : "");
                TextRenderer.DrawText(g, targetText, captionFont, new Point(x, y),
                    color, TextFormatFlags.NoPrefix);
            }
            else if (hasSelection)
            {
                TextRenderer.DrawText(g, "目标：等待有效尺寸", captionFont, new Point(x, y),
                    Palette.PreviewMuted, TextFormatFlags.NoPrefix);
            }
        }

        private void DrawEmptyState(Graphics g, RectangleF viewport)
        {
            float centerX = viewport.Left + viewport.Width / 2F;
            float top = viewport.Top + viewport.Height / 2F - 34F;
            using (Pen pen = new Pen(Palette.PreviewLine, 1.4F))
            {
                pen.DashStyle = DashStyle.Dash;
                g.DrawRectangle(pen, centerX - 38F, top, 76F, 48F);
                g.DrawLine(pen, centerX - 10F, top + 24F, centerX + 10F, top + 24F);
                g.DrawLine(pen, centerX, top + 14F, centerX, top + 34F);
            }
            Rectangle title = new Rectangle((int)viewport.Left, (int)top + 60,
                (int)viewport.Width, 24);
            TextRenderer.DrawText(g, "从左侧选择一个窗口", headerFont, title,
                Palette.PreviewText,
                TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter);
            Rectangle hint = new Rectangle((int)viewport.Left, (int)top + 86,
                (int)viewport.Width, 22);
            TextRenderer.DrawText(g, "这里会显示目标尺寸在屏幕上的位置", captionFont, hint,
                Palette.PreviewMuted,
                TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                headerFont.Dispose();
                captionFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
