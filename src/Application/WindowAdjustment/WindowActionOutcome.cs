using System.Drawing;

namespace WindowResizer.Application.WindowAdjustment
{
    internal enum WindowActionStatus
    {
        Success,
        WindowUnavailable,
        PermissionDenied,
        MoveFailed
    }

    internal sealed class WindowActionOutcome
    {
        public readonly WindowActionStatus Status;
        public readonly Rectangle BoundsAfter;

        internal WindowActionOutcome(WindowActionStatus status, Rectangle boundsAfter)
        {
            Status = status;
            BoundsAfter = boundsAfter;
        }
    }
}
