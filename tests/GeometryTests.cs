using System;
using System.Drawing;
using WindowResizer;

namespace WindowResizerTests
{
    internal static class Program
    {
        private static int failures;

        [STAThread]
        private static int Main()
        {
            Run("仅居中时保持原尺寸", CenterKeepsCurrentSize);
            Run("仅居中使用窗口所在屏幕工作区", CenterUsesCurrentScreen);
            Run("4:3 尺寸保留边距", Fit43KeepsMargin);
            Run("窄屏按宽度回退 4:3", Fit43FallsBackForNarrowScreen);
            Run("调整尺寸但不居中时保持位置", ResizeWithoutCenterKeepsPosition);
            Run("调整尺寸并居中时使用新尺寸", ResizeWithCenterUsesNewSize);
            Run("尺寸超出工作区时给出提示条件", SizeExceedsWorkAreaIsDetected);
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void CenterKeepsCurrentSize()
        {
            Rectangle result = Geometry.CenterIn(new Rectangle(0, 0, 1920, 1040),
                new Rectangle(100, 80, 800, 600));
            Equal(800, result.Width);
            Equal(600, result.Height);
        }

        private static void CenterUsesCurrentScreen()
        {
            Rectangle result = Geometry.CenterIn(new Rectangle(0, 0, 1920, 1040),
                new Rectangle(100, 80, 800, 600));
            Equal(560, result.Left);
            Equal(220, result.Top);

            Rectangle leftScreen = Geometry.CenterIn(new Rectangle(-1920, 0, 1920, 1040),
                new Rectangle(-1800, 80, 800, 600));
            Equal(-1360, leftScreen.Left);
            Equal(220, leftScreen.Top);
        }

        private static void Fit43KeepsMargin()
        {
            Size size = Geometry.Fit43(new Rectangle(0, 0, 1920, 1440));
            Equal(1876, size.Width);
            Equal(1408, size.Height);
        }

        private static void Fit43FallsBackForNarrowScreen()
        {
            Size size = Geometry.Fit43(new Rectangle(0, 0, 800, 1200));
            Equal(768, size.Width);
            Equal(576, size.Height);
        }

        private static void ResizeWithoutCenterKeepsPosition()
        {
            Rectangle result = Geometry.TargetRect(
                new Rectangle(0, 0, 1920, 1040),
                new Rectangle(100, 120, 800, 600),
                1280, 720, false);
            Equal(100, result.Left);
            Equal(120, result.Top);
            Equal(1280, result.Width);
            Equal(720, result.Height);
        }

        private static void ResizeWithCenterUsesNewSize()
        {
            Rectangle result = Geometry.TargetRect(
                new Rectangle(0, 0, 1920, 1040),
                new Rectangle(100, 120, 800, 600),
                1280, 720, true);
            Equal(320, result.Left);
            Equal(160, result.Top);
            Equal(1280, result.Width);
            Equal(720, result.Height);
        }

        private static void SizeExceedsWorkAreaIsDetected()
        {
            AssertTrue(Geometry.ExceedsWorkArea(new Rectangle(0, 0, 1920, 1040), 1920, 1440));
            AssertTrue(!Geometry.ExceedsWorkArea(new Rectangle(0, 0, 1920, 1040), 1280, 720));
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
            if (!condition) throw new Exception("expected true");
        }
    }
}