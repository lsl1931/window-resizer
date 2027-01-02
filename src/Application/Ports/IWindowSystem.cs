using System;
using System.Collections.Generic;
using System.Drawing;
using WindowResizer.Application.WindowAdjustment;

namespace WindowResizer.Application.Ports
{
    internal enum WindowMoveFailure
    {
        None,
        AccessDenied,
        Unknown
    }

    internal enum WindowKind
    {
        AppWindow,
        OwnWindow,
        SystemShell,
        NonAppWindow,
        Missing
    }

    internal sealed class WindowMoveResult
    {
        public readonly bool Success;
        public readonly WindowMoveFailure Failure;

        internal WindowMoveResult(bool success, WindowMoveFailure failure)
        {
            Success = success;
            Failure = failure;
        }
    }

    internal interface IWindowSystem
    {
        IList<WindowSnapshot> EnumerateWindows(IntPtr ownWindow);
        IntPtr ForegroundWindow();
        WindowKind ClassifyWindow(IntPtr window, IntPtr ownWindow);
        string WindowTitle(IntPtr window);
        Rectangle WorkArea(IntPtr window);
        bool Exists(IntPtr window);
        bool IsResponsive(IntPtr window);
        Rectangle WindowBounds(IntPtr window);
        void RestoreForAction(IntPtr window);
        WindowMoveResult Move(IntPtr window, Rectangle target);
    }
}
