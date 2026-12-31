namespace WindowResizer.Domain
{
    internal enum WindowAdjustmentIssue
    {
        None,
        NoSelection,
        InvalidDimensions
    }

    internal sealed class WindowAdjustmentDecision
    {
        public readonly bool HasSelection;
        public readonly bool CanApply;
        public readonly bool Oversize;
        public readonly bool CenterAfterResize;
        public readonly WindowAdjustmentIssue Issue;
        public readonly int Width;
        public readonly int Height;

        internal WindowAdjustmentDecision(bool hasSelection, bool canApply, bool oversize,
            bool centerAfterResize, WindowAdjustmentIssue issue, int width, int height)
        {
            HasSelection = hasSelection;
            CanApply = canApply;
            Oversize = oversize;
            CenterAfterResize = centerAfterResize;
            Issue = issue;
            Width = width;
            Height = height;
        }
    }
}
