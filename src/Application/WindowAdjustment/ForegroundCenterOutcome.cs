using System;
using System.Drawing;

namespace WindowResizer.Application.WindowAdjustment
{
    internal enum ForegroundCenterStatus
    {
        Success,
        NoForegroundWindow,
        OwnWindow,
        SystemShell,
        NotAppWindow,
        WindowUnavailable,
        PermissionDenied,
        MoveFailed
    }

    internal sealed class ForegroundCenterOutcome
    {
        public readonly ForegroundCenterStatus Status;
        public readonly IntPtr TargetWindow;
        public readonly Rectangle BoundsAfter;

        internal ForegroundCenterOutcome(ForegroundCenterStatus status, IntPtr targetWindow,
            Rectangle boundsAfter)
        {
            Status = status;
            TargetWindow = targetWindow;
            BoundsAfter = boundsAfter;
        }
    }
}
