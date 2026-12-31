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
