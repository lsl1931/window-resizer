using System;
using System.Drawing;
using WindowResizer.Domain;

namespace WindowResizerDomainTests
{
    internal static class Program
    {
        private static int failures;

        [STAThread]
        private static int Main()
        {
            Run("纯规则：未选择窗口时不能应用", UnselectedCannotApply);
            Run("纯规则：非法尺寸不能应用", InvalidDimensionsCannotApply);
            Run("纯规则：合法尺寸可以应用", ValidDimensionsCanApply);
            Run("纯规则：超出工作区只提醒不阻止", OversizeWarnsButCanApply);
            Run("纯规则：尺寸只接受一万以内的整数", DimensionParserBounds);
            Run("纯规则：版本比较识别新旧", VersionCompareWorks);
            Run("纯规则：居中后位置按目标尺寸计算", CenterUsesTargetSize);
            Run("纯规则：4比3尺寸保留边距", Fit43KeepsMargin);
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void UnselectedCannotApply()
        {
            WindowAdjustmentDecision decision = WindowAdjustmentRules.Evaluate(
                false, "1280", "720", 1920, 1080, false);
            AssertTrue(!decision.HasSelection);
            AssertTrue(!decision.CanApply);
            AssertTrue(decision.Issue == WindowAdjustmentIssue.NoSelection);
        }

        private static void InvalidDimensionsCannotApply()
        {
            WindowAdjustmentDecision decision = WindowAdjustmentRules.Evaluate(
                true, "0", "720", 1920, 1080, false);
            AssertTrue(decision.HasSelection);
            AssertTrue(!decision.CanApply);
            AssertTrue(decision.Issue == WindowAdjustmentIssue.InvalidDimensions);
        }

        private static void ValidDimensionsCanApply()
        {
            WindowAdjustmentDecision decision = WindowAdjustmentRules.Evaluate(
                true, "1280", "720", 1920, 1080, true);
            AssertTrue(decision.HasSelection);
            AssertTrue(decision.CanApply);
            AssertTrue(!decision.Oversize);
            AssertTrue(decision.CenterAfterResize);
            AssertTrue(decision.Issue == WindowAdjustmentIssue.None);
            Equal(1280, decision.Width);
            Equal(720, decision.Height);
        }

        private static void OversizeWarnsButCanApply()
        {
            WindowAdjustmentDecision decision = WindowAdjustmentRules.Evaluate(
                true, "4000", "3000", 2560, 1392, false);
            AssertTrue(decision.CanApply);
            AssertTrue(decision.Oversize);
        }

        private static void DimensionParserBounds()
        {
            int value;
            AssertTrue(!DimensionRules.TryParse("0", out value));
            AssertTrue(!DimensionRules.TryParse("10001", out value));
            AssertTrue(!DimensionRules.TryParse("-1", out value));
            AssertTrue(!DimensionRules.TryParse("72.5", out value));
            AssertTrue(!DimensionRules.TryParse("1e3", out value));
            AssertTrue(DimensionRules.TryParse("10000", out value) && value == 10000);
            AssertTrue(DimensionRules.TryParse("1", out value) && value == 1);
        }

        private static void VersionCompareWorks()
        {
            Equal(0, VersionNumber.Compare("0.2.0", "v0.2.0"));
            AssertTrue(VersionNumber.Compare("0.2.0", "v0.2.1") < 0);
            AssertTrue(VersionNumber.Compare("0.2.0", "v1.0.0") < 0);
            AssertTrue(VersionNumber.Compare("0.2.0", "v0.1.9") > 0);
            Equal(0, VersionNumber.Compare("0.2", "v0.2.0"));
        }

        private static void CenterUsesTargetSize()
        {
            Rectangle result = WindowGeometry.TargetRect(
                new Rectangle(0, 0, 1920, 1040),
                new Rectangle(100, 120, 800, 600),
                1280, 720, true);
            Equal(320, result.Left);
            Equal(160, result.Top);
            Equal(1280, result.Width);
            Equal(720, result.Height);
        }

        private static void Fit43KeepsMargin()
        {
            Size size = WindowGeometry.Fit43(new Rectangle(0, 0, 1920, 1440));
            Equal(1876, size.Width);
            Equal(1408, size.Height);
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine("FAIL " + name + ": " + ex.Message);
            }
        }

        private static void Equal(int expected, int actual)
        {
            if (expected != actual)
                throw new Exception("expected " + expected + ", got " + actual);
        }

        private static void AssertTrue(bool condition)
        {
            if (!condition) throw new Exception("assertion failed");
        }
    }
}
