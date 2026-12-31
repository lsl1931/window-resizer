using System.Drawing;

namespace WindowResizer.Domain
{
    internal static class WindowAdjustmentRules
    {
        public static WindowAdjustmentDecision Evaluate(bool hasSelection,
            string widthText, string heightText, int workAreaWidth, int workAreaHeight,
            bool centerAfterResize)
        {
            if (!hasSelection)
            {
                return new WindowAdjustmentDecision(false, false, false, centerAfterResize,
                    WindowAdjustmentIssue.NoSelection, 0, 0);
            }

            int width;
            int height;
            if (!DimensionRules.TryParse(widthText, out width) ||
                !DimensionRules.TryParse(heightText, out height))
            {
                return new WindowAdjustmentDecision(true, false, false, centerAfterResize,
                    WindowAdjustmentIssue.InvalidDimensions, 0, 0);
            }

            bool oversize = WindowGeometry.ExceedsWorkArea(
                new Rectangle(0, 0, workAreaWidth, workAreaHeight), width, height);
            return new WindowAdjustmentDecision(true, true, oversize, centerAfterResize,
                WindowAdjustmentIssue.None, width, height);
        }
    }
}
