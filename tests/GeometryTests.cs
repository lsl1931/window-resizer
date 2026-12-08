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
            Run("版本号相同时不提示更新", SameVersionIsUpToDate);
            Run("远端版本更新时提示更新", NewerRemoteVersionIsDetected);
            Run("远端版本更旧时不提示", OlderRemoteVersionIsIgnored);
            Run("版本号前缀 v 与预发段不影响比较", VersionPrefixAndPrereleaseAreNormalized);
            Run("从发布接口读出标签", ReleaseTagIsParsed);
            Run("从发布接口读出更新说明", ReleaseNotesAreParsed);
            Run("接口内容非法时返回空", MalformedResponseReturnsNull);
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

        private static void SameVersionIsUpToDate()
        {
            Equal(0, UpdateCheck.Compare("0.2.0", "v0.2.0"));
        }

        private static void NewerRemoteVersionIsDetected()
        {
            AssertTrue(UpdateCheck.Compare("0.2.0", "v0.2.1") < 0);
            AssertTrue(UpdateCheck.Compare("0.2.0", "v0.3.0") < 0);
            AssertTrue(UpdateCheck.Compare("0.2.0", "v1.0.0") < 0);
        }

        private static void OlderRemoteVersionIsIgnored()
        {
            AssertTrue(UpdateCheck.Compare("0.2.0", "v0.1.9") > 0);
            AssertTrue(UpdateCheck.Compare("0.2.0", "v0.1.1") > 0);
        }

        // 0.2 与 0.2.0 是同一个版本，写法不同不该判成"有更新"。
        private static void VersionPrefixAndPrereleaseAreNormalized()
        {
            Equal(0, UpdateCheck.Compare("0.2.0", "v0.2.0-beta.1"));
            AssertTrue(UpdateCheck.Compare("0.2.0", "v0.2.1-rc1") < 0);
            Equal(0, UpdateCheck.Compare("0.2", "v0.2.0"));
            AssertTrue(UpdateCheck.Compare("0.2", "v0.2.1") < 0);
        }

        private static void ReleaseTagIsParsed()
        {
            string json = "{\"tag_name\": \"v0.3.0\", \"name\": \"WindowResizer 0.3.0\"}";
            EqualString("v0.3.0", UpdateService.ReadTag(json));
        }

        private static void ReleaseNotesAreParsed()
        {
            string json = "{\"tag_name\": \"v0.3.0\", \"body\": \"line1\\nline2\"}";
            EqualString("line1\nline2", UpdateService.ReadBody(json));
        }

        private static void MalformedResponseReturnsNull()
        {
            AssertTrue(UpdateService.ReadTag("") == null);
            AssertTrue(UpdateService.ReadTag("<html>rate limited</html>") == null);
            AssertTrue(UpdateService.ReadBody("{\"tag_name\": \"v0.3.0\"}") == null);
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

        private static void EqualString(string expected, string actual)
        {
            if (expected != actual)
                throw new Exception("expected \"" + expected + "\", got \"" + actual + "\"");
        }
    }
}