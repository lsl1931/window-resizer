using System;
using System.Collections.Generic;
using System.Drawing;
using WindowResizer.Application.Ports;
using WindowResizer.Domain;

namespace WindowResizer.Application.WindowAdjustment
{
    internal sealed class WindowAdjustmentService
    {
        private readonly IWindowSystem windows;

        public WindowAdjustmentService(IWindowSystem windows)
        {
            this.windows = windows;
        }

        public IList<WindowSnapshot> EnumerateWindows(IntPtr ownWindow)
        {
            return windows.EnumerateWindows(ownWindow);
        }

        public string WindowTitle(IntPtr handle)
        {
            return windows.WindowTitle(handle);
        }

        public ForegroundCenterOutcome CenterForegroundWindow(IntPtr ownWindow)
        {
            IntPtr target = windows.ForegroundWindow();
            WindowKind kind = windows.ClassifyWindow(target, ownWindow);
            if (kind == WindowKind.OwnWindow)
                return new ForegroundCenterOutcome(ForegroundCenterStatus.OwnWindow, target, Rectangle.Empty);
            if (kind == WindowKind.SystemShell)
                return new ForegroundCenterOutcome(ForegroundCenterStatus.SystemShell, target, Rectangle.Empty);
            if (kind == WindowKind.NonAppWindow)
                return new ForegroundCenterOutcome(ForegroundCenterStatus.NotAppWindow, target, Rectangle.Empty);
            if (kind == WindowKind.Missing)
                return new ForegroundCenterOutcome(ForegroundCenterStatus.NoForegroundWindow, target, Rectangle.Empty);

            WindowActionOutcome outcome = CenterWindow(target);
            if (outcome.Status == WindowActionStatus.Success)
                return new ForegroundCenterOutcome(ForegroundCenterStatus.Success, target, outcome.BoundsAfter);
            if (outcome.Status == WindowActionStatus.WindowUnavailable)
                return new ForegroundCenterOutcome(ForegroundCenterStatus.WindowUnavailable, target, Rectangle.Empty);
            if (outcome.Status == WindowActionStatus.PermissionDenied)
                return new ForegroundCenterOutcome(ForegroundCenterStatus.PermissionDenied, target, Rectangle.Empty);
            return new ForegroundCenterOutcome(ForegroundCenterStatus.MoveFailed, target, Rectangle.Empty);
        }

        public bool WindowExists(IntPtr handle)
        {
            return windows.Exists(handle);
        }

        public bool IsWindowUsable(IntPtr handle)
        {
            return windows.Exists(handle) && windows.IsResponsive(handle);
        }

        public Rectangle WindowBounds(IntPtr handle)
        {
            return windows.WindowBounds(handle);
        }

        public Rectangle WorkArea(IntPtr handle)
        {
            return windows.WorkArea(handle);
        }

        public WindowActionOutcome ApplyResolution(IntPtr handle, int width, int height,
            bool center)
        {
            if (!IsWindowUsable(handle))
                return new WindowActionOutcome(WindowActionStatus.WindowUnavailable, Rectangle.Empty);

            windows.RestoreForAction(handle);
            Rectangle bounds = windows.WindowBounds(handle);
            Rectangle area = windows.WorkArea(handle);
            Rectangle target = WindowGeometry.TargetRect(area, bounds, width, height, center);
            return MoveToTarget(handle, target);
        }

        public WindowActionOutcome CenterWindow(IntPtr handle)
        {
            if (!IsWindowUsable(handle))
                return new WindowActionOutcome(WindowActionStatus.WindowUnavailable, Rectangle.Empty);

            windows.RestoreForAction(handle);
            Rectangle bounds = windows.WindowBounds(handle);
            Rectangle area = windows.WorkArea(handle);
            return MoveToTarget(handle, WindowGeometry.CenterIn(area, bounds));
        }

        private WindowActionOutcome MoveToTarget(IntPtr handle, Rectangle target)
        {
            WindowMoveResult result = windows.Move(handle, target);
            if (!result.Success)
            {
                WindowActionStatus status = result.Failure == WindowMoveFailure.AccessDenied
                    ? WindowActionStatus.PermissionDenied
                    : WindowActionStatus.MoveFailed;
                return new WindowActionOutcome(status, Rectangle.Empty);
            }
            return new WindowActionOutcome(WindowActionStatus.Success, windows.WindowBounds(handle));
        }
    }
}
