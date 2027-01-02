using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WindowResizer;
using WindowResizer.Application.Ports;
using WindowResizer.Application.Preferences;
using WindowResizer.Application.Updating;
using WindowResizer.Application.WindowAdjustment;
using WindowResizer.Domain;
using WindowResizer.Presentation.Controls;
using WindowResizer.Platform.Windows;
using WindowResizer.Platform.Settings;
using WindowResizer.Platform.Updates;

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
            Run("全部文字与背景色对比度达到 4.5 比 1", ContrastPairsMeetAccessibility);
            Run("未选择窗口时禁用应用且给出选择提示", StateUnselectedDisablesApply);
            Run("已选择且尺寸合法时可应用", StateSelectedValidEnablesApply);
            Run("勾选居中后按钮文案包含并居中", StateCenterCheckedChangesApplyText);
            Run("超出屏幕工作区只警告不阻止应用", StateOversizeWarnsButAllowsApply);
            Run("空输入或越界或非数字输入时禁用并提示原因", StateInvalidInputsShowError);
            Run("输入非法时绝不残留上一次填入成功的提示", StateInvalidInputOverridesOldSuccessMessage);
            Run("输入恢复合法后立即清除旧的输入错误状态", StateRecoveryClearsError);
            Run("尺寸解析拒绝负数小数和超过一万", DimensionParserRejectsOutOfRange);
            Run("缓动函数端点精确且单调无过冲", EaseOutEndpointsAndMonotonic);
            Run("动画中途打断改向时数值连续不跳变", AnimationInterruptContinuity);
            Run("开关轨道圆角在窄高度下不被退化成直角矩形", SwitchTrackKeepsRoundedCorners);
            Run("从 GitHub 接口提取匹配版本的安装包地址与 SHA256", UpdateAssetExtractionWorks);
            Run("拒绝非官方域名或非匹配版本的安装包地址", UpdateAssetExtractionRejectsUntrusted);
            Run("SHA256 计算结果与已知哈希一致", Sha256HexMatchesKnownDigest);
            Run("静默安装参数包含无交互与指定目录", SilentInstallArgsAreCorrect);
            Run("安装引导脚本只重启成功结果且失败回退旧程序", ApplyScriptHasSafeFallback);
            Run("真实含嵌套 uploader 对象的 GitHub JSON 能正确解析安装包", RealGitHubJsonWithNestedUploaderParses);
            Run("窗口列表控件开启双缓冲避免悬停重绘闪烁", BufferedListViewIsDoubleBuffered);
            Run("窗口列表命中测试按行高和可见范围返回行号", BufferedListViewHitTestingUsesRowHeight);
            Run("窗口列表选择变化事件、清空与越界归一行为正确", BufferedListViewSelectionEventsAndBounds);
            Run("读取已最大化窗口的尺寸不会把它还原变小", ReadingMaximizedWindowBoundsDoesNotRestoreIt);
            Run("主窗口能用真实依赖构造而不访问网络或改动窗口", MainFormConstructsWithWiredServices);
            Run("目标预览能绘制空、正常和越界状态", ResizePreviewDrawsAllStates);
            Run("居中开关：保存后重新创建仍然记得", CenterPreferencePersistsAcrossInstances);
            Run("主窗口：启动时恢复居中开关并写回新选择", MainFormRestoresAndSavesCenterPreference);
            Run("快捷键组合：解析、显示与合法性规则", HotKeyGestureRules);
            Run("偏好设置：快捷键与托盘提示一起保存并恢复", HotKeyAndTrayPreferencesPersistTogether);
            Run("偏好设置：非法快捷键按未设置处理", InvalidHotKeyPreferenceIsTreatedAsUnset);
            Run("全局快捷键：重复注册同一组合返回被占用且释放后可恢复", RealGlobalHotKeyReportsConflictAndReleases);
            Run("全局快捷键录入：钩子吞掉修饰键后仍能正确识别修饰键", HotKeyCaptureTracksModifiers);
            Run("单实例：同一时间只能有一个持有者", SingleInstanceGuardOnlyOneOwner);
            Run("主窗口：启动时注册已保存的快捷键并显示", MainFormRegistersSavedHotKey);
            Run("主窗口：启动时快捷键被占用则标明未生效", MainFormMarksOccupiedHotKey);
            Run("主窗口：录制新快捷键成功后保存并立即生效", MainFormRecordsHotKey);
            Run("主窗口：录制时不合规或被占用则保留旧快捷键，Esc 取消恢复", MainFormKeepsOldHotKeyWhenOccupied);
            Run("主窗口：清除快捷键后不再注册并保存为空", MainFormClearsHotKey);
            Run("主窗口：按快捷键居中前台窗口且不改选中项和输入", MainFormHotKeyCentersForegroundAndSyncsWithoutChangingSelection);
            Run("主窗口：前台是本工具时按快捷键不移动", MainFormHotKeyIgnoresOwnForeground);
            Run("主窗口：关闭按钮收起到托盘，托盘退出才真正关闭", MainFormClosesToTrayAndExitsFromTrayMenu);
            Run("更新回退：能从官方发布页读出标签、安装包和指纹", GitHubWebFallbackParsesReleasePages);
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void CenterKeepsCurrentSize()
        {
            Rectangle result = WindowGeometry.CenterIn(new Rectangle(0, 0, 1920, 1040),
                new Rectangle(100, 80, 800, 600));
            Equal(800, result.Width);
            Equal(600, result.Height);
        }

        private static void CenterUsesCurrentScreen()
        {
            Rectangle result = WindowGeometry.CenterIn(new Rectangle(0, 0, 1920, 1040),
                new Rectangle(100, 80, 800, 600));
            Equal(560, result.Left);
            Equal(220, result.Top);

            Rectangle leftScreen = WindowGeometry.CenterIn(new Rectangle(-1920, 0, 1920, 1040),
                new Rectangle(-1800, 80, 800, 600));
            Equal(-1360, leftScreen.Left);
            Equal(220, leftScreen.Top);
        }

        private static void Fit43KeepsMargin()
        {
            Size size = WindowGeometry.Fit43(new Rectangle(0, 0, 1920, 1440));
            Equal(1876, size.Width);
            Equal(1408, size.Height);
        }

        private static void Fit43FallsBackForNarrowScreen()
        {
            Size size = WindowGeometry.Fit43(new Rectangle(0, 0, 800, 1200));
            Equal(768, size.Width);
            Equal(576, size.Height);
        }

        private static void ResizeWithoutCenterKeepsPosition()
        {
            Rectangle result = WindowGeometry.TargetRect(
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
            Rectangle result = WindowGeometry.TargetRect(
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
            AssertTrue(WindowGeometry.ExceedsWorkArea(new Rectangle(0, 0, 1920, 1040), 1920, 1440));
            AssertTrue(!WindowGeometry.ExceedsWorkArea(new Rectangle(0, 0, 1920, 1040), 1280, 720));
        }

        private static void SameVersionIsUpToDate()
        {
            Equal(0, VersionNumber.Compare("0.2.0", "v0.2.0"));
        }

        private static void NewerRemoteVersionIsDetected()
        {
            AssertTrue(VersionNumber.Compare("0.2.0", "v0.2.1") < 0);
            AssertTrue(VersionNumber.Compare("0.2.0", "v0.3.0") < 0);
            AssertTrue(VersionNumber.Compare("0.2.0", "v1.0.0") < 0);
        }

        private static void OlderRemoteVersionIsIgnored()
        {
            AssertTrue(VersionNumber.Compare("0.2.0", "v0.1.9") > 0);
            AssertTrue(VersionNumber.Compare("0.2.0", "v0.1.1") > 0);
        }

        // 0.2 与 0.2.0 是同一个版本，写法不同不该判成"有更新"。
        private static void VersionPrefixAndPrereleaseAreNormalized()
        {
            Equal(0, VersionNumber.Compare("0.2.0", "v0.2.0-beta.1"));
            AssertTrue(VersionNumber.Compare("0.2.0", "v0.2.1-rc1") < 0);
            Equal(0, VersionNumber.Compare("0.2", "v0.2.0"));
            AssertTrue(VersionNumber.Compare("0.2", "v0.2.1") < 0);
        }

        private static void ReleaseTagIsParsed()
        {
            string json = "{\"tag_name\": \"v0.3.0\", \"name\": \"WindowResizer 0.3.0\"}";
            ReleaseInfo info = GitHubReleaseJson.Parse(json);
            AssertTrue(info != null);
            EqualString("v0.3.0", info.Tag);
        }

        private static void ReleaseNotesAreParsed()
        {
            string json = "{\"tag_name\": \"v0.3.0\", \"body\": \"line1\\nline2\"}";
            ReleaseInfo info = GitHubReleaseJson.Parse(json);
            AssertTrue(info != null);
            EqualString("line1\nline2", info.Notes);
        }

        private static void MalformedResponseReturnsNull()
        {
            AssertTrue(GitHubReleaseJson.Parse("") == null);
            AssertTrue(GitHubReleaseJson.Parse("<html>rate limited</html>") == null);
            ReleaseInfo info = GitHubReleaseJson.Parse("{\"tag_name\": \"v0.3.0\"}");
            AssertTrue(info != null && info.Notes == null);
        }

        private const string UpdateRepositoryPath = "/lsl1931/window-resizer";
        private const string UpdateAssetPrefix = "WindowResizer-Setup-";

        private static ReleasePackage SelectPackage(string json, string tag)
        {
            ReleaseInfo info = GitHubReleaseJson.Parse(json);
            if (info == null) return null;
            return ReleaseAssetPolicy.Select(tag, info.Assets, UpdateRepositoryPath, UpdateAssetPrefix);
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

        private static void ContrastPairsMeetAccessibility()
        {
            Color[][] pairs = Palette.ContrastPairs();
            AssertTrue(pairs.Length > 15);
            for (int i = 0; i < pairs.Length; i++)
            {
                double ratio = Palette.ContrastRatio(pairs[i][0], pairs[i][1]);
                if (ratio < 4.5)
                    throw new Exception("对比度组合 #" + i + " 只有 " + ratio.ToString("0.00"));
            }
        }

        private static void StateUnselectedDisablesApply()
        {
            UiSnapshot s = UiStateLogic.Resolve(false, "1280", "720", 1920, 1080, false, "", false);
            AssertTrue(!s.CanApply);
            AssertTrue(s.Notice == NoticeKind.Hint);
            EqualString("应用分辨率", s.ApplyText);
            AssertTrue(s.NoticeText.Contains("选择一个窗口"));
        }

        private static void StateSelectedValidEnablesApply()
        {
            UiSnapshot s = UiStateLogic.Resolve(true, "1280", "720", 1920, 1080, false, "", false);
            AssertTrue(s.CanApply);
            EqualString("应用 1280 × 720", s.ApplyText);
            AssertTrue(!s.StatusIsError);
            AssertTrue(s.Notice == NoticeKind.Hint);
        }

        private static void StateCenterCheckedChangesApplyText()
        {
            UiSnapshot s = UiStateLogic.Resolve(true, "1920", "1080", 2560, 1392, true, "", false);
            EqualString("应用 1920 × 1080 并居中", s.ApplyText);
            AssertTrue(s.CenterHelpText.Contains("中央"));
        }

        private static void StateOversizeWarnsButAllowsApply()
        {
            UiSnapshot s = UiStateLogic.Resolve(true, "4000", "3000", 2560, 1392, false, "", false);
            AssertTrue(s.CanApply);
            AssertTrue(s.Notice == NoticeKind.Warning);
            AssertTrue(s.Oversize);
            AssertTrue(s.NoticeText.Contains("2560"));
        }

        private static void StateInvalidInputsShowError()
        {
            string[] badPairs = new string[] { "", "1280", "1280", "", "0", "720", "10001", "720", "abc", "720", "-5", "720", "12.5", "720" };
            for (int i = 0; i < badPairs.Length; i += 2)
            {
                UiSnapshot s = UiStateLogic.Resolve(true, badPairs[i], badPairs[i + 1], 1920, 1080, false, "", false);
                AssertTrue(!s.CanApply);
                AssertTrue(s.StatusIsError);
                AssertTrue(s.Notice == NoticeKind.Error);
                AssertTrue(s.StatusColor == Palette.Error);
                AssertTrue(s.StatusText.Contains("1–10000"));
            }
        }

        private static void StateInvalidInputOverridesOldSuccessMessage()
        {
            UiSnapshot s = UiStateLogic.Resolve(true, "1920", "", 1920, 1080, false,
                "已填入 1920 × 1080，点击应用生效", false);
            AssertTrue(!s.CanApply);
            AssertTrue(s.StatusIsError);
            AssertTrue(s.StatusText.Contains("1–10000"));
            AssertTrue(!s.StatusText.Contains("已填入"));
        }

        private static void StateRecoveryClearsError()
        {
            UiSnapshot s = UiStateLogic.Resolve(true, "1280", "720", 1920, 1080, false,
                "宽度和高度需为 1–10000 之间的整数", true);
            AssertTrue(s.CanApply);
            AssertTrue(!s.StatusIsError);
            AssertTrue(s.StatusColor != Palette.Error);
            AssertTrue(!s.StatusText.Contains("1–10000"));
        }

        private static void DimensionParserRejectsOutOfRange()
        {
            int v;
            AssertTrue(!DimensionRules.TryParse("0", out v));
            AssertTrue(!DimensionRules.TryParse("10001", out v));
            AssertTrue(!DimensionRules.TryParse("-1", out v));
            AssertTrue(!DimensionRules.TryParse("72.5", out v));
            AssertTrue(!DimensionRules.TryParse("1e3", out v));
            AssertTrue(DimensionRules.TryParse("10000", out v) && v == 10000);
            AssertTrue(DimensionRules.TryParse("1", out v) && v == 1);
        }

        private static void EaseOutEndpointsAndMonotonic()
        {
            AssertNear(0F, MotionMath.EaseOut(0F), 0.0001F);
            AssertNear(1F, MotionMath.EaseOut(1F), 0.0001F);
            AssertNear(0F, MotionMath.EaseOut(-0.5F), 0.0001F);
            AssertNear(1F, MotionMath.EaseOut(1.5F), 0.0001F);
            float prev = 0F;
            for (int i = 1; i <= 20; i++)
            {
                float t = i / 20F;
                float v = MotionMath.EaseOut(t);
                AssertTrue(v >= prev && v <= 1F);
                prev = v;
            }
            AssertTrue(MotionMath.EaseOut(0.5F) > 0.5F);
        }

        private static void AnimationInterruptContinuity()
        {
            // 向 1 前进 50ms
            float mid = MotionMath.Advance(0F, 1F, 50, 180);
            AssertTrue(mid > 0.05F && mid < 1F);
            // 立即反向朝 0 走 50ms：从当前值 mid 出发，结果必须介于 0 与 mid 之间，绝不跳回 0 或 1
            float back = MotionMath.Advance(mid, 0F, 50, 180);
            AssertTrue(back > 0F && back < mid);
            // 到点必须精确到位
            AssertNear(1F, MotionMath.Advance(0.6F, 1F, 200, 180), 0.0001F);
            AssertNear(0.6F, MotionMath.Advance(0.6F, 1F, 0, 180), 0.0001F);
        }

        private static void SwitchTrackKeepsRoundedCorners()
        {
            using (GraphicsPath path = DrawKit.RoundRect(new Rectangle(0, 1, 43, 22), 11))
            {
                // 若宽高判断误用 2*radius=22 与高度 21 比较，会退化成矩形（仅 5 个顶点、无圆弧）。
                AssertTrue(path.PointCount >= 8);
                RectangleF b = path.GetBounds();
                AssertTrue(b.Width >= 42F && b.Height >= 21F);
            }
        }

        private static void UpdateAssetExtractionWorks()
        {
            string json = "{ \"tag_name\": \"v0.3.0\", \"assets\": [" +
                "{ \"name\": \"Source.zip\", \"browser_download_url\": \"https://github.com/lsl1931/window-resizer/archive/refs/tags/v0.3.0.zip\" }," +
                "{ \"name\": \"WindowResizer-Setup-0.3.0.exe\", \"size\": 12345, " +
                "\"browser_download_url\": \"https://github.com/lsl1931/window-resizer/releases/download/v0.3.0/WindowResizer-Setup-0.3.0.exe\", " +
                "\"digest\": \"sha256:14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06\" } ] }";
            ReleasePackage package = SelectPackage(json, "v0.3.0");
            AssertTrue(package != null);
            EqualString("WindowResizer-Setup-0.3.0.exe", package.FileName);
            EqualString("https://github.com/lsl1931/window-resizer/releases/download/v0.3.0/WindowResizer-Setup-0.3.0.exe", package.DownloadUrl);
            EqualString("14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06", package.Sha256Hex);
        }

        private static void UpdateAssetExtractionRejectsUntrusted()
        {
            // 非官方域名一律拒绝
            string evilHost = "{ \"tag_name\": \"v0.3.0\", \"assets\": [{ \"name\": \"WindowResizer-Setup-0.3.0.exe\", " +
                "\"browser_download_url\": \"https://evil.example.com/WindowResizer-Setup-0.3.0.exe\", " +
                "\"digest\": \"sha256:14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06\" }] }";
            AssertTrue(SelectPackage(evilHost, "v0.3.0") == null);

            // http 明文链接一律拒绝
            string plainHttp = evilHost.Replace("https://evil.example.com", "http://github.com");
            AssertTrue(SelectPackage(plainHttp, "v0.3.0") == null);

            // 版本号不匹配的安装包拒绝（避免拿到别的版本安装包）
            string wrongVer = "{ \"tag_name\": \"v0.3.0\", \"assets\": [{ \"name\": \"WindowResizer-Setup-0.2.1.exe\", " +
                "\"browser_download_url\": \"https://github.com/lsl1931/window-resizer/releases/download/v0.2.1/WindowResizer-Setup-0.2.1.exe\", " +
                "\"digest\": \"sha256:14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06\" }] }";
            AssertTrue(SelectPackage(wrongVer, "v0.3.0") == null);

            // 缺少 SHA-256 digest 时拒绝下载运行（宁可报错不跑未校验文件）
            string noDigest = "{ \"tag_name\": \"v0.3.0\", \"assets\": [{ \"name\": \"WindowResizer-Setup-0.3.0.exe\", " +
                "\"browser_download_url\": \"https://github.com/lsl1931/window-resizer/releases/download/v0.3.0/WindowResizer-Setup-0.3.0.exe\" }] }";
            AssertTrue(SelectPackage(noDigest, "v0.3.0") == null);
        }

        private static void RealGitHubJsonWithNestedUploaderParses()
        {
            // 与 GitHub Releases API 真实返回结构一致：assets 项里 uploader 是嵌套对象，且包含 own "name" 字段，
            // 如果简单正则 [^{}]* 匹配就会被 uploader 的 } 截断而漏掉外层资产 name。
            string realShaped = "{\"url\":\"https://api.github.com/repos/lsl1931/window-resizer/releases/1\","
                + "\"tag_name\":\"v0.2.1\",\"assets\":[{\"url\":\"https://api.github.com/repos/lsl1931/window-resizer/releases/assets/123\","
                + "\"id\":123,\"name\":\"WindowResizer-Setup-0.2.1.exe\",\"label\":\"\","
                + "\"uploader\":{\"login\":\"github-actions[bot]\",\"id\":41898282,\"name\":\"bot\",\"type\":\"Bot\"},"
                + "\"content_type\":\"application/x-msdownload\",\"size\":2298308,"
                + "\"digest\":\"sha256:14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06\","
                + "\"browser_download_url\":\"https://github.com/lsl1931/window-resizer/releases/download/v0.2.1/WindowResizer-Setup-0.2.1.exe\"}]}";
            ReleasePackage package = SelectPackage(realShaped, "v0.2.1");
            AssertTrue(package != null);
            EqualString("https://github.com/lsl1931/window-resizer/releases/download/v0.2.1/WindowResizer-Setup-0.2.1.exe", package.DownloadUrl);
            EqualString("14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06", package.Sha256Hex);
            AssertTrue(!package.DownloadUrl.Contains("bot"));
        }

        private static void Sha256HexMatchesKnownDigest()
        {
            string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wrs-sha-test-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                System.IO.File.WriteAllBytes(file, new byte[] { (byte)'a', (byte)'b', (byte)'c' });
                EqualString("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", new Sha256FileHasher().ComputeSha256Hex(file));
            }
            finally { if (System.IO.File.Exists(file)) System.IO.File.Delete(file); }
        }

        private static void SilentInstallArgsAreCorrect()
        {
            string args = PowerShellUpdateInstaller.BuildSilentInstallArgs("C:\\Software\\WindowResizer\\");
            AssertTrue(args.Contains("/VERYSILENT"));
            AssertTrue(args.Contains("/SUPPRESSMSGBOXES"));
            AssertTrue(args.Contains("/NORESTART"));
            AssertTrue(args.Contains("/DIR=\"C:\\Software\\WindowResizer\""));
        }

        private static void ApplyScriptHasSafeFallback()
        {
            string script = PowerShellUpdateInstaller.BuildApplyScript(4321, "C:\\Temp\\setup.exe", "C:\\Apps\\WR", "C:\\Apps\\WR\\WindowResizer.exe", "C:\\Temp\\log.txt");
            AssertTrue(script.Contains("4321"));
            AssertTrue(script.Contains("ExitCode") || script.Contains("$rc"));
            AssertTrue(script.Contains("WindowResizer.exe"));
            AssertTrue(script.Contains("VERYSILENT"));
        }

        private static void BufferedListViewIsDoubleBuffered()
        {
            using (BufferedListView view = new BufferedListView())
            {
                AssertTrue(view.IsDoubleBufferedForTest);
                AssertTrue(view.UsesOptimizedDoubleBufferForTest);
            }
        }

        private static void BufferedListViewHitTestingUsesRowHeight()
        {
            using (BufferedListView view = new BufferedListView())
            {
                view.Size = new Size(320, 200);
                view.ItemHeight = 60;
                for (int i = 0; i < 5; i++)
                view.AddItem(new WindowItem(new WindowSnapshot(
                    new IntPtr(i + 1), "W" + i, "p.exe", 800, 600, ""), null));
                Equal(0, view.IndexFromPoint(new Point(10, 0)));
                Equal(1, view.IndexFromPoint(new Point(10, 61)));
                Equal(3, view.IndexFromPoint(new Point(10, 199)));
                Equal(-1, view.IndexFromPoint(new Point(10, 200)));
                Equal(-1, view.IndexFromPoint(new Point(-1, 10)));
            }
        }

        private static void BufferedListViewSelectionEventsAndBounds()
        {
            using (BufferedListView view = new BufferedListView())
            {
                view.Size = new Size(320, 200);
                view.ItemHeight = 60;
                view.AddItem(new WindowItem(new WindowSnapshot(
                    new IntPtr(1), "Alpha", "a.exe", 800, 600, ""), null));
                view.AddItem(new WindowItem(new WindowSnapshot(
                    new IntPtr(2), "Beta", "b.exe", 800, 600, ""), null));
                view.AddItem(new WindowItem(new WindowSnapshot(
                    new IntPtr(3), "Gamma", "c.exe", 800, 600, ""), null));
                int changes = 0;
                view.SelectedIndexChanged += delegate { changes++; };
                Equal(-1, view.SelectedIndex);
                view.SelectedIndex = 1;
                Equal(1, view.SelectedIndex);
                EqualString("Beta", view.SelectedItem.Title);
                Equal(1, changes);
                view.SelectedIndex = 1;
                Equal(1, changes);
                view.SelectedIndex = 99;
                Equal(-1, view.SelectedIndex);
                Equal(2, changes);
                view.SelectedIndex = 2;
                Equal(2, view.SelectedIndex);
                view.ClearItems();
                Equal(-1, view.SelectedIndex);
                Equal(0, view.Items.Count);
                Equal(4, changes);
            }
        }

        private static void ReadingMaximizedWindowBoundsDoesNotRestoreIt()
        {
            using (Form window = new Form())
            {
                window.StartPosition = FormStartPosition.Manual;
                window.Location = new Point(60, 60);
                window.Size = new Size(640, 420);
                window.Show();
                window.WindowState = FormWindowState.Maximized;
                Application.DoEvents();
                AssertTrue(window.WindowState == FormWindowState.Maximized);

                // 选中窗口时读取当前矩形：必须保持最大化状态不变
                Win32WindowSystem system = new Win32WindowSystem();
                Rectangle bounds = system.WindowBounds(window.Handle);
                AssertTrue(bounds.Width > 0 && bounds.Height > 0);
                AssertTrue(window.WindowState == FormWindowState.Maximized);

                // 只有真正执行动作时才会按需还原
                system.RestoreForAction(window.Handle);
                Application.DoEvents();
                AssertTrue(window.WindowState == FormWindowState.Normal);
            }
        }

        private static void MainFormConstructsWithWiredServices()
        {
            using (MainForm form = CreateMainForm(
                new UserPreferences(new MemoryUserPreferencesStore())))
            {
                AssertTrue(form.Text == "窗口分辨率助手");
                AssertTrue(form.Controls.Count > 0);
            }
        }

        private static void CenterPreferencePersistsAcrossInstances()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "wrs-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string settingsPath = Path.Combine(directory, "settings.ini");
                UserPreferences first = new UserPreferences(
                    new IniUserPreferencesStore(settingsPath));
                AssertTrue(!first.CenterAfterResize);

                first.SetCenterAfterResize(true);
                UserPreferences second = new UserPreferences(
                    new IniUserPreferencesStore(settingsPath));
                AssertTrue(second.CenterAfterResize);

                second.SetCenterAfterResize(false);
                UserPreferences third = new UserPreferences(
                    new IniUserPreferencesStore(settingsPath));
                AssertTrue(!third.CenterAfterResize);

                File.WriteAllText(settingsPath, "centerAfterResize=not-a-bool");
                UserPreferences invalid = new UserPreferences(
                    new IniUserPreferencesStore(settingsPath));
                AssertTrue(!invalid.CenterAfterResize);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static void MainFormRestoresAndSavesCenterPreference()
        {
            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            store.Stored.CenterAfterResize = true;
            using (MainForm form = CreateMainForm(new UserPreferences(store)))
            {
                SwitchCheck center = (SwitchCheck)typeof(MainForm).GetField("centerCheck",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
                AssertTrue(center.Checked);

                center.Checked = false;
                AssertTrue(!store.Stored.CenterAfterResize);
                AssertTrue(!new UserPreferences(store).CenterAfterResize);
            }
        }

        private static MainForm CreateMainForm(UserPreferences preferences)
        {
            return CreateMainFormWithFakes(new FakeWindowSystem(), new FakeGlobalHotKey(), preferences, false);
        }

        private static MainForm CreateMainFormWithFakes(FakeWindowSystem windows, FakeGlobalHotKey hotKey,
            UserPreferences preferences)
        {
            return CreateMainFormWithFakes(windows, hotKey, preferences, true);
        }

        private static MainForm CreateMainFormWithFakes(FakeWindowSystem windows, FakeGlobalHotKey hotKey,
            UserPreferences preferences, bool useFakeWindows)
        {
            string executablePath = "C:\\Apps\\WR\\WindowResizer.exe";
            UpdateSettings settings = new UpdateSettings(BuildInfo.CurrentVersion,
                "/lsl1931/window-resizer", "WindowResizer-Setup-",
                "C:\\Apps\\WR", executablePath);
            UpdateService updateService = new UpdateService(settings,
                new GitHubReleaseSource(settings),
                new HttpUpdateDownloader(settings.CurrentVersion),
                new Sha256FileHasher(),
                new PowerShellUpdateInstaller(settings.InstallDirectory, settings.RestartExecutablePath));
            WindowAdjustmentService service = useFakeWindows
                ? new WindowAdjustmentService(windows)
                : new WindowAdjustmentService(new Win32WindowSystem());
            return new MainForm(
                service,
                new ShellIconCache(),
                updateService,
                preferences,
                hotKey);
        }

        private static void GitHubWebFallbackParsesReleasePages()
        {
            string repository = "/lsl1931/window-resizer";
            EqualString("v0.3.1", GitHubWebReleaseFallback.ExtractTag(
                new Uri("https://github.com/lsl1931/window-resizer/releases/tag/v0.3.1"),
                repository));
            AssertTrue(GitHubWebReleaseFallback.ExtractTag(
                new Uri("https://github.com/lsl1931/window-resizer/releases/tag/not-a-version"),
                repository) == null);
            AssertTrue(GitHubWebReleaseFallback.ExtractTag(
                new Uri("https://evil.example/lsl1931/window-resizer/releases/tag/v0.3.1"),
                repository) == null);

            string digest = "adc7888545b8ce3d4c5ee5d7fe39368a355f20388b170cc8356dd9a0ff16c699";
            string html = "<li><a href=\"/lsl1931/window-resizer/releases/download/v0.3.1/" +
                "WindowResizer-Setup-0.3.1.exe\"><span>WindowResizer-Setup-0.3.1.exe</span></a>" +
                "<span>sha256:" + digest + "</span></li>";
            ReleaseAssetCandidate asset = GitHubWebReleaseFallback.ParseAsset(html, "v0.3.1",
                "WindowResizer-Setup-0.3.1.exe", repository);
            AssertTrue(asset != null);
            EqualString("https://github.com/lsl1931/window-resizer/releases/download/v0.3.1/" +
                "WindowResizer-Setup-0.3.1.exe", asset.DownloadUrl);
            EqualString("sha256:" + digest, asset.Digest);

            AssertTrue(GitHubWebReleaseFallback.ParseAsset(
                "<li><a href=\"/lsl1931/window-resizer/releases/download/v0.3.1/" +
                "WindowResizer-Setup-0.3.1.exe\">installer</a></li>",
                "v0.3.1", "WindowResizer-Setup-0.3.1.exe", repository) == null);
            AssertTrue(GitHubWebReleaseFallback.ParseAsset(html, "v0.3.1",
                "WindowResizer-Setup-9.9.9.exe", repository) == null);
        }

        private static void HotKeyGestureRules()
        {
            HotKeyGesture gesture;
            AssertTrue(HotKeyGesture.TryParse("Alt+W", out gesture));
            AssertTrue(gesture.Modifiers == HotKeyModifiers.Alt);
            Equal(0x57, gesture.KeyCode);
            EqualString("Alt+W", gesture.Display);

            AssertTrue(HotKeyGesture.TryParse("ctrl+shift+f12", out gesture));
            EqualString("Ctrl+Shift+F12", gesture.Display);
            AssertTrue(HotKeyGesture.TryParse("Win+Left", out gesture));
            EqualString("Win+Left", gesture.Display);

            AssertTrue(!HotKeyGesture.TryParse("W", out gesture));
            AssertTrue(!HotKeyGesture.TryParse("Shift+W", out gesture));
            AssertTrue(!HotKeyGesture.TryParse("Ctrl+Alt", out gesture));
            AssertTrue(!HotKeyGesture.TryParse("Alt+Esc", out gesture));
            AssertTrue(!HotKeyGesture.TryParse("Alt+Alt+W", out gesture));
            AssertTrue(!HotKeyGesture.TryParse("", out gesture));
            AssertTrue(!HotKeyGesture.TryParse("Hyper+W", out gesture));
            AssertTrue(!HotKeyGesture.TryParse("Alt+W+Q", out gesture));
            AssertTrue(!HotKeyGesture.TryCreate(HotKeyModifiers.None, 0x57, out gesture));
            AssertTrue(!HotKeyGesture.TryCreate(HotKeyModifiers.Alt, 0x1B, out gesture));
            AssertTrue(HotKeyGesture.TryCreate(HotKeyModifiers.Control | HotKeyModifiers.Alt, 0x51, out gesture));
            EqualString("Ctrl+Alt+Q", gesture.Display);
        }

        private static void HotKeyAndTrayPreferencesPersistTogether()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "wrs-hotkey-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string settingsPath = Path.Combine(directory, "settings.ini");
                HotKeyGesture gesture;
                AssertTrue(HotKeyGesture.TryParse("Alt+W", out gesture));
                UserPreferences first = new UserPreferences(new IniUserPreferencesStore(settingsPath));
                AssertTrue(!first.CenterHotKey.HasValue);
                AssertTrue(!first.TrayHintShown);

                first.SetCenterHotKey(gesture);
                first.MarkTrayHintShown();
                first.SetCenterAfterResize(true);

                UserPreferences second = new UserPreferences(new IniUserPreferencesStore(settingsPath));
                AssertTrue(second.CenterHotKey.HasValue);
                EqualString("Alt+W", second.CenterHotKey.Value.Display);
                AssertTrue(second.TrayHintShown);
                AssertTrue(second.CenterAfterResize);

                second.SetCenterHotKey(null);
                UserPreferences third = new UserPreferences(new IniUserPreferencesStore(settingsPath));
                AssertTrue(!third.CenterHotKey.HasValue);
                AssertTrue(third.TrayHintShown);
                AssertTrue(third.CenterAfterResize);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static void InvalidHotKeyPreferenceIsTreatedAsUnset()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "wrs-hotkey-invalid-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string settingsPath = Path.Combine(directory, "settings.ini");
                File.WriteAllText(settingsPath,
                    "centerAfterResize=true\r\ncenterHotKey=Not+A+HotKey\r\ntrayHintShown=true\r\n");
                UserPreferences preferences = new UserPreferences(
                    new IniUserPreferencesStore(settingsPath));
                AssertTrue(!preferences.CenterHotKey.HasValue);
                AssertTrue(preferences.CenterAfterResize);
                AssertTrue(preferences.TrayHintShown);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static void RealGlobalHotKeyReportsConflictAndReleases()
        {
            HotKeyGesture gesture;
            AssertTrue(HotKeyGesture.TryCreate(
                HotKeyModifiers.Control | HotKeyModifiers.Alt | HotKeyModifiers.Shift, 0x87, out gesture));
            using (Win32GlobalHotKey first = new Win32GlobalHotKey())
            using (Win32GlobalHotKey second = new Win32GlobalHotKey())
            {
                AssertTrue(first.Register(gesture) == HotKeyRegistrationStatus.Success);
                AssertTrue(second.Register(gesture) == HotKeyRegistrationStatus.Occupied);
                first.Unregister();
                AssertTrue(second.Register(gesture) == HotKeyRegistrationStatus.Success);
                second.Unregister();
            }
        }

        private static void SingleInstanceGuardOnlyOneOwner()
        {
            string name = "Local\\WindowResizer.Test." + Guid.NewGuid().ToString("N");
            using (SingleInstanceGuard first = SingleInstanceGuard.Acquire(name))
            {
                AssertTrue(first.IsFirstInstance);
                using (SingleInstanceGuard second = SingleInstanceGuard.Acquire(name))
                {
                    AssertTrue(!second.IsFirstInstance);
                }
            }
            using (SingleInstanceGuard third = SingleInstanceGuard.Acquire(name))
            {
                AssertTrue(third.IsFirstInstance);
            }
        }

        private static void HotKeyCaptureTracksModifiers()
        {
            const int WM_KEYDOWN = 0x0100;
            const int WM_KEYUP = 0x0101;
            const int WM_SYSKEYDOWN = 0x0104;
            const int WM_SYSKEYUP = 0x0105;
            using (Win32GlobalHotKey hotKey = new Win32GlobalHotKey())
            {
                HotKeyCaptureEventArgs captured = null;
                hotKey.CaptureCompleted += delegate(object sender, HotKeyCaptureEventArgs e) { captured = e; };

                // Alt 按下被钩子吞掉，不会进入窗口消息；随后按 W 仍必须带上 Alt
                hotKey.BeginCaptureForTest();
                hotKey.SimulateKeyEventForTest(WM_SYSKEYDOWN, 0xA4);
                AssertTrue(captured == null);
                hotKey.SimulateKeyEventForTest(WM_SYSKEYDOWN, 0x57);
                AssertTrue(captured != null);
                AssertTrue(!captured.Cancelled);
                AssertTrue(captured.Modifiers == HotKeyModifiers.Alt);
                Equal(0x57, captured.KeyCode);

                // 左 Ctrl + 左 Shift + F，且已抬起的 Alt 不能残留
                captured = null;
                hotKey.BeginCaptureForTest();
                hotKey.SimulateKeyEventForTest(WM_KEYDOWN, 0xA2);
                hotKey.SimulateKeyEventForTest(WM_KEYDOWN, 0xA0);
                hotKey.SimulateKeyEventForTest(WM_SYSKEYUP, 0xA4);
                hotKey.SimulateKeyEventForTest(WM_KEYDOWN, 0x46);
                AssertTrue(captured != null);
                AssertTrue(captured.Modifiers == (HotKeyModifiers.Control | HotKeyModifiers.Shift));
                Equal(0x46, captured.KeyCode);

                // Esc 始终取消
                captured = null;
                hotKey.BeginCaptureForTest();
                hotKey.SimulateKeyEventForTest(WM_KEYDOWN, 0x1B);
                AssertTrue(captured != null && captured.Cancelled);

                // 普通单键原样上报，由上层判为不合规
                captured = null;
                hotKey.BeginCaptureForTest();
                hotKey.SimulateKeyEventForTest(WM_KEYDOWN, 0x57);
                AssertTrue(captured != null && !captured.Cancelled);
                AssertTrue(captured.Modifiers == HotKeyModifiers.None);
                Equal(0x57, captured.KeyCode);
            }
        }

        private static void MainFormRegistersSavedHotKey()
        {
            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            store.Stored.CenterHotKey = "Alt+W";
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            using (MainForm form = CreateMainFormWithFakes(new FakeWindowSystem(), hotKey,
                new UserPreferences(store)))
            {
                AssertTrue(hotKey.Registered.HasValue);
                EqualString("Alt+W", hotKey.Registered.Value.Display);
                EqualString("快捷键 Alt+W", ReadField<ActionButton>(form, "hotKeyButton").Text);
            }
            AssertTrue(hotKey.Disposed);
        }

        private static void MainFormMarksOccupiedHotKey()
        {
            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            store.Stored.CenterHotKey = "Alt+W";
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            hotKey.RegisterResult = HotKeyRegistrationStatus.Occupied;
            using (MainForm form = CreateMainFormWithFakes(new FakeWindowSystem(), hotKey,
                new UserPreferences(store)))
            {
                AssertTrue(!hotKey.Registered.HasValue);
                EqualString("快捷键 Alt+W（未生效）", ReadField<ActionButton>(form, "hotKeyButton").Text);
                EqualString("Alt+W", store.Stored.CenterHotKey);
            }
        }

        private static void MainFormRecordsHotKey()
        {
            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            using (MainForm form = CreateMainFormWithFakes(new FakeWindowSystem(), hotKey,
                new UserPreferences(store)))
            {
                form.Show();
                Application.DoEvents();
                ActionButton button = ReadField<ActionButton>(form, "hotKeyButton");
                ActionButton clear = ReadField<ActionButton>(form, "clearHotKeyButton");
                EqualString("快捷键 未设置", button.Text);
                AssertTrue(!clear.Visible);
                AssertTrue(hotKey.RegisterCalls.Count == 0);

                ClickControl(button);
                AssertTrue(hotKey.Capturing);
                AssertTrue(button.Text.Contains("请按新组合键"));
                AssertTrue(clear.Visible);
                AssertTrue(ReadField<Label>(form, "statusText").Text.Contains("至少包含 Ctrl"));

                hotKey.CompleteCapture(HotKeyModifiers.Alt, 0x57);
                AssertTrue(hotKey.Registered.HasValue);
                EqualString("Alt+W", hotKey.Registered.Value.Display);
                EqualString("Alt+W", store.Stored.CenterHotKey);
                EqualString("快捷键 Alt+W", button.Text);
                AssertTrue(!clear.Visible);
                AssertTrue(!hotKey.Capturing);
            }
        }

        private static void MainFormKeepsOldHotKeyWhenOccupied()
        {
            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            store.Stored.CenterHotKey = "Alt+W";
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            using (MainForm form = CreateMainFormWithFakes(new FakeWindowSystem(), hotKey,
                new UserPreferences(store)))
            {
                ActionButton button = ReadField<ActionButton>(form, "hotKeyButton");
                Label status = ReadField<Label>(form, "statusText");
                AssertTrue(hotKey.Registered.HasValue);
                ClickControl(button);
                AssertTrue(!hotKey.Registered.HasValue);
                AssertTrue(hotKey.Capturing);

                // 只有普通键：不合规，停在录制状态且不注册
                hotKey.CompleteCapture(HotKeyModifiers.None, 0x57);
                AssertTrue(status.Text.Contains("至少包含 Ctrl"));
                AssertTrue(button.Text.Contains("请按新组合键"));
                AssertTrue(hotKey.Capturing);
                Equal(1, hotKey.RegisterCalls.Count);

                // 被占用：提示原因并保留旧设置，继续录制等待换一个组合
                hotKey.RegisterResult = HotKeyRegistrationStatus.Occupied;
                hotKey.CompleteCapture(HotKeyModifiers.Control | HotKeyModifiers.Alt, 0x51);
                AssertTrue(status.Text.Contains("已被其他程序占用"));
                EqualString("Alt+W", store.Stored.CenterHotKey);
                AssertTrue(button.Text.Contains("请按新组合键"));
                AssertTrue(hotKey.Capturing);
                AssertTrue(!hotKey.Registered.HasValue);

                // Esc 取消：恢复旧快捷键，保存的值不变
                hotKey.RegisterResult = HotKeyRegistrationStatus.Success;
                hotKey.CancelCapture();
                AssertTrue(hotKey.Registered.HasValue);
                EqualString("Alt+W", hotKey.Registered.Value.Display);
                EqualString("快捷键 Alt+W", button.Text);
                EqualString("Alt+W", store.Stored.CenterHotKey);
                AssertTrue(!hotKey.Capturing);
            }
        }

        private static void MainFormClearsHotKey()
        {
            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            store.Stored.CenterHotKey = "Alt+W";
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            using (MainForm form = CreateMainFormWithFakes(new FakeWindowSystem(), hotKey,
                new UserPreferences(store)))
            {
                form.Show();
                Application.DoEvents();
                ActionButton button = ReadField<ActionButton>(form, "hotKeyButton");
                ActionButton clear = ReadField<ActionButton>(form, "clearHotKeyButton");
                ClickControl(button);
                AssertTrue(clear.Visible);
                ClickControl(clear);
                EqualString("", store.Stored.CenterHotKey);
                EqualString("快捷键 未设置", button.Text);
                AssertTrue(!clear.Visible);
                AssertTrue(!hotKey.Registered.HasValue);
                AssertTrue(!hotKey.Capturing);
            }
        }

        private static void MainFormHotKeyCentersForegroundAndSyncsWithoutChangingSelection()
        {
            FakeWindowSystem windows = new FakeWindowSystem();
            IntPtr alpha = new IntPtr(1);
            IntPtr beta = new IntPtr(2);
            windows.Snapshots.Add(new WindowSnapshot(alpha, "Alpha", "a.exe", 800, 600, ""));
            windows.Snapshots.Add(new WindowSnapshot(beta, "Beta", "b.exe", 640, 480, ""));
            windows.BoundsByHandle[alpha] = new Rectangle(100, 120, 800, 600);
            windows.BoundsByHandle[beta] = new Rectangle(20, 30, 640, 480);
            windows.Foreground = beta;
            windows.ForegroundTitle = "Beta";
            windows.ForegroundKind = WindowKind.AppWindow;

            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            using (MainForm form = CreateMainFormWithFakes(windows, hotKey, new UserPreferences(store)))
            {
                InvokePrivate(form, "RefreshWindows", false);
                BufferedListView list = ReadField<BufferedListView>(form, "windowList");
                list.SelectedIndex = 0;
                TextBox widthInput = ReadField<TextBox>(form, "widthInput");
                TextBox heightInput = ReadField<TextBox>(form, "heightInput");
                EqualString("800", widthInput.Text);
                EqualString("600", heightInput.Text);

                hotKey.Press();

                AssertTrue(windows.LastMovedHandle == beta);
                Equal(1, windows.MoveCalls);
                Equal(640, windows.LastTarget.Left);
                Equal(280, windows.LastTarget.Top);
                Equal(0, list.SelectedIndex);
                EqualString("800", widthInput.Text);
                EqualString("600", heightInput.Text);
                EqualString("已将 Beta 居中", ReadField<Label>(form, "statusText").Text);
                WindowItem betaItem = list.Items[1] as WindowItem;
                AssertTrue(betaItem != null && betaItem.Width == 640 && betaItem.Height == 480);
            }
        }

        private static void MainFormHotKeyIgnoresOwnForeground()
        {
            FakeWindowSystem windows = new FakeWindowSystem();
            windows.Foreground = new IntPtr(55);
            windows.ForegroundKind = WindowKind.OwnWindow;
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            using (MainForm form = CreateMainFormWithFakes(windows, hotKey,
                new UserPreferences(new MemoryUserPreferencesStore())))
            {
                hotKey.Press();
                Equal(0, windows.MoveCalls);
                Equal(0, windows.RestoreCalls);
                AssertTrue(ReadField<Label>(form, "statusText").Text.Contains("本工具"));
            }
        }

        private static void MainFormClosesToTrayAndExitsFromTrayMenu()
        {
            MemoryUserPreferencesStore store = new MemoryUserPreferencesStore();
            FakeGlobalHotKey hotKey = new FakeGlobalHotKey();
            MainForm form = CreateMainFormWithFakes(new FakeWindowSystem(), hotKey,
                new UserPreferences(store));
            try
            {
                form.Show();
                Application.DoEvents();
                AssertTrue(form.Visible);
                form.Close();
                Application.DoEvents();
                AssertTrue(!form.IsDisposed);
                AssertTrue(!form.Visible);
                AssertTrue(store.Stored.TrayHintShown);
                AssertTrue(!hotKey.Disposed);

                InvokePrivate(form, "ShowMainWindowFromTray");
                Application.DoEvents();
                AssertTrue(form.Visible);

                InvokePrivate(form, "ExitApplication");
                Application.DoEvents();
                AssertTrue(form.IsDisposed);
                AssertTrue(hotKey.Disposed);
            }
            finally
            {
                if (!form.IsDisposed) form.Dispose();
            }
        }

        private static T ReadField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new Exception("missing field " + name);
            return (T)field.GetValue(target);
        }

        private static void ClickControl(Control control)
        {
            MethodInfo onClick = typeof(Control).GetMethod("OnClick",
                BindingFlags.Instance | BindingFlags.NonPublic);
            onClick.Invoke(control, new object[] { EventArgs.Empty });
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null) throw new Exception("missing method " + methodName);
            return method.Invoke(target, args);
        }

        private static void ResizePreviewDrawsAllStates()
        {
            using (ResizePreview preview = new ResizePreview())
            {
                preview.Size = new Size(480, 240);
                using (Bitmap bitmap = new Bitmap(preview.Width, preview.Height))
                {
                    preview.SetState(false, new Rectangle(0, 0, 1920, 1080),
                        Rectangle.Empty, false, Rectangle.Empty, false, false);
                    preview.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

                    Rectangle current = new Rectangle(100, 120, 960, 640);
                    Rectangle target = new Rectangle(320, 160, 1280, 720);
                    preview.SetState(true, new Rectangle(0, 0, 1920, 1040),
                        current, true, target, true, false);
                    preview.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

                    preview.SetState(true, new Rectangle(0, 0, 1920, 1040),
                        current, true, new Rectangle(0, 0, 4000, 3000), false, true);
                    preview.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }
            }
        }

        private static void AssertNear(float expected, float actual, float tolerance)
        {
            if (Math.Abs(expected - actual) > tolerance)
                throw new Exception("expected " + expected + ", got " + actual);
        }

        private static void EqualString(string expected, string actual)
        {
            if (expected != actual)
                throw new Exception("expected \"" + expected + "\", got \"" + actual + "\"");
        }
    }

    internal sealed class MemoryUserPreferencesStore : IUserPreferencesStore
    {
        public StoredUserPreferences Stored = new StoredUserPreferences();
        public bool FailOnSave;

        public StoredUserPreferences Load()
        {
            return Copy(Stored);
        }

        public void Save(StoredUserPreferences preferences)
        {
            if (FailOnSave) throw new IOException("模拟写盘失败");
            Stored = Copy(preferences);
        }

        private static StoredUserPreferences Copy(StoredUserPreferences source)
        {
            return new StoredUserPreferences
            {
                CenterAfterResize = source.CenterAfterResize,
                CenterHotKey = source.CenterHotKey ?? "",
                TrayHintShown = source.TrayHintShown
            };
        }
    }

    internal sealed class FakeWindowSystem : IWindowSystem
    {
        public readonly List<WindowSnapshot> Snapshots = new List<WindowSnapshot>();
        public readonly Dictionary<IntPtr, Rectangle> BoundsByHandle = new Dictionary<IntPtr, Rectangle>();
        public IntPtr Foreground = IntPtr.Zero;
        public WindowKind ForegroundKind = WindowKind.AppWindow;
        public string ForegroundTitle = "";
        public Rectangle Area = new Rectangle(0, 0, 1920, 1040);
        public Rectangle DefaultBounds = new Rectangle(100, 120, 800, 600);
        public bool Responsive = true;
        public bool ExistsResult = true;
        public WindowMoveFailure MoveFailure = WindowMoveFailure.None;
        public int RestoreCalls;
        public int MoveCalls;
        public IntPtr LastMovedHandle;
        public Rectangle LastTarget;

        public IList<WindowSnapshot> EnumerateWindows(IntPtr ownWindow)
        {
            return Snapshots;
        }

        public IntPtr ForegroundWindow()
        {
            return Foreground;
        }

        public WindowKind ClassifyWindow(IntPtr window, IntPtr ownWindow)
        {
            if (window == IntPtr.Zero) return WindowKind.Missing;
            return window == Foreground ? ForegroundKind : WindowKind.Missing;
        }

        public string WindowTitle(IntPtr window)
        {
            return window == Foreground ? ForegroundTitle : "窗口";
        }

        public Rectangle WorkArea(IntPtr window)
        {
            return Area;
        }

        public bool Exists(IntPtr window)
        {
            return ExistsResult && window != IntPtr.Zero;
        }

        public bool IsResponsive(IntPtr window)
        {
            return Responsive;
        }

        public Rectangle WindowBounds(IntPtr window)
        {
            Rectangle bounds;
            if (BoundsByHandle.TryGetValue(window, out bounds)) return bounds;
            return DefaultBounds;
        }

        public void RestoreForAction(IntPtr window)
        {
            RestoreCalls++;
        }

        public WindowMoveResult Move(IntPtr window, Rectangle target)
        {
            MoveCalls++;
            LastMovedHandle = window;
            LastTarget = target;
            if (MoveFailure != WindowMoveFailure.None)
                return new WindowMoveResult(false, MoveFailure);
            BoundsByHandle[window] = target;
            return new WindowMoveResult(true, WindowMoveFailure.None);
        }
    }

    internal sealed class FakeGlobalHotKey : IGlobalHotKey
    {
        public readonly List<string> RegisterCalls = new List<string>();
        public HotKeyRegistrationStatus RegisterResult = HotKeyRegistrationStatus.Success;
        public HotKeyGesture? Registered;
        public bool Capturing;
        public bool BeginCaptureResult = true;
        public int BeginCaptureCalls;
        public bool Disposed;

        public event EventHandler Pressed;
        public event EventHandler<HotKeyCaptureEventArgs> CaptureCompleted;

        public HotKeyRegistrationStatus Register(HotKeyGesture gesture)
        {
            RegisterCalls.Add(gesture.Display);
            HotKeyRegistrationStatus result = RegisterResult;
            Registered = result == HotKeyRegistrationStatus.Success ? (HotKeyGesture?)gesture : null;
            return result;
        }

        public void Unregister()
        {
            Registered = null;
        }

        public bool BeginCapture()
        {
            BeginCaptureCalls++;
            Capturing = BeginCaptureResult;
            return BeginCaptureResult;
        }

        public void EndCapture()
        {
            Capturing = false;
        }

        public void Press()
        {
            EventHandler handler = Pressed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public void CompleteCapture(HotKeyModifiers modifiers, int keyCode)
        {
            Capturing = false;
            EventHandler<HotKeyCaptureEventArgs> handler = CaptureCompleted;
            if (handler != null) handler(this, new HotKeyCaptureEventArgs(false, modifiers, keyCode));
        }

        public void CancelCapture()
        {
            Capturing = false;
            EventHandler<HotKeyCaptureEventArgs> handler = CaptureCompleted;
            if (handler != null) handler(this, new HotKeyCaptureEventArgs(true, HotKeyModifiers.None, 0x1B));
        }

        public void Dispose()
        {
            Registered = null;
            Capturing = false;
            Disposed = true;
        }
    }
}
