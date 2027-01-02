using System;
using System.Collections.Generic;
using System.Drawing;
using WindowResizer.Application.Ports;
using WindowResizer.Application.WindowAdjustment;

namespace WindowResizerApplicationTests
{
    internal static class Program
    {
        private static int failures;

        [STAThread]
        private static int Main()
        {
            Run("窗口业务：调整尺寸但不居中时保留位置", ResizeWithoutCenterKeepsPosition);
            Run("窗口业务：调整并居中按新尺寸计算", ResizeAndCenterUsesNewSize);
            Run("窗口业务：仅居中保持原尺寸", CenterKeepsCurrentSize);
            Run("窗口业务：权限不足返回明确结果", PermissionDeniedIsExplicit);
            Run("窗口业务：窗口消失时不碰窗口", MissingWindowIsNotTouched);
            Run("窗口业务：窗口无响应时不碰窗口", UnresponsiveWindowIsNotTouched);
            Run("窗口业务：列表来自窗口系统接口", EnumerationComesFromGateway);
            Run("快捷键业务：前台普通窗口只居中并返回目标", ForegroundAppWindowIsCentered);
            Run("快捷键业务：前台是本工具时不碰窗口", ForegroundOwnWindowIsNotTouched);
            Run("快捷键业务：前台是桌面或任务栏时不碰窗口", ForegroundSystemShellIsNotTouched);
            Run("快捷键业务：前台不是应用窗口时不碰窗口", ForegroundNonAppWindowIsNotTouched);
            Run("快捷键业务：没有前台窗口时不碰窗口", MissingForegroundWindowIsNotTouched);
            Run("快捷键业务：前台窗口权限不足时返回明确结果", ForegroundPermissionDeniedIsExplicit);
            Run("快捷键业务：前台窗口无响应时不碰窗口", ForegroundUnresponsiveWindowIsNotTouched);
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void ResizeWithoutCenterKeepsPosition()
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            WindowActionOutcome outcome = service.ApplyResolution(new IntPtr(1), 1280, 720, false);

            AssertTrue(outcome.Status == WindowActionStatus.Success);
            AssertTrue(fake.RestoreCalls == 1);
            AssertTrue(fake.MoveCalls == 1);
            Equal(100, fake.LastTarget.Left);
            Equal(120, fake.LastTarget.Top);
            Equal(1280, fake.LastTarget.Width);
            Equal(720, fake.LastTarget.Height);
            Equal(1280, outcome.BoundsAfter.Width);
            Equal(720, outcome.BoundsAfter.Height);
        }

        private static void ResizeAndCenterUsesNewSize()
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            WindowActionOutcome outcome = service.ApplyResolution(new IntPtr(1), 1280, 720, true);

            AssertTrue(outcome.Status == WindowActionStatus.Success);
            Equal(320, fake.LastTarget.Left);
            Equal(160, fake.LastTarget.Top);
            Equal(1280, fake.LastTarget.Width);
            Equal(720, fake.LastTarget.Height);
        }

        private static void CenterKeepsCurrentSize()
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            WindowActionOutcome outcome = service.CenterWindow(new IntPtr(1));

            AssertTrue(outcome.Status == WindowActionStatus.Success);
            Equal(560, fake.LastTarget.Left);
            Equal(220, fake.LastTarget.Top);
            Equal(800, fake.LastTarget.Width);
            Equal(600, fake.LastTarget.Height);
        }

        private static void PermissionDeniedIsExplicit()
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            fake.MoveFailure = WindowMoveFailure.AccessDenied;
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            WindowActionOutcome outcome = service.ApplyResolution(new IntPtr(1), 1280, 720, false);

            AssertTrue(outcome.Status == WindowActionStatus.PermissionDenied);
            AssertTrue(outcome.BoundsAfter.IsEmpty);
        }

        private static void MissingWindowIsNotTouched()
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            fake.ExistsResult = false;
            WindowAdjustmentService service = new WindowAdjustmentService(fake);

            AssertTrue(service.ApplyResolution(new IntPtr(1), 1280, 720, false).Status ==
                WindowActionStatus.WindowUnavailable);
            AssertTrue(service.CenterWindow(new IntPtr(1)).Status ==
                WindowActionStatus.WindowUnavailable);
            AssertTrue(fake.RestoreCalls == 0);
            AssertTrue(fake.MoveCalls == 0);
        }

        private static void UnresponsiveWindowIsNotTouched()
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            fake.ResponsiveResult = false;
            WindowAdjustmentService service = new WindowAdjustmentService(fake);

            AssertTrue(service.ApplyResolution(new IntPtr(1), 1280, 720, false).Status ==
                WindowActionStatus.WindowUnavailable);
            AssertTrue(fake.RestoreCalls == 0);
            AssertTrue(fake.MoveCalls == 0);
        }

        private static void EnumerationComesFromGateway()
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            fake.Snapshots.Add(new WindowSnapshot(new IntPtr(1), "Alpha", "a.exe", 800, 600, "a.exe"));
            fake.Snapshots.Add(new WindowSnapshot(new IntPtr(2), "Beta", "b.exe", 1024, 768, "b.exe"));
            WindowAdjustmentService service = new WindowAdjustmentService(fake);

            IList<WindowSnapshot> snapshots = service.EnumerateWindows(new IntPtr(99));
            AssertTrue(snapshots.Count == 2);
            AssertTrue(snapshots[1].Title == "Beta");
        }

        private static FakeWindowSystem ForegroundFake(WindowKind kind)
        {
            FakeWindowSystem fake = new FakeWindowSystem();
            fake.ForegroundHandle = new IntPtr(7);
            fake.ForegroundKind = kind;
            fake.Title = "记事本";
            return fake;
        }

        private static void ForegroundAppWindowIsCentered()
        {
            FakeWindowSystem fake = ForegroundFake(WindowKind.AppWindow);
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            ForegroundCenterOutcome outcome = service.CenterForegroundWindow(new IntPtr(99));

            AssertTrue(outcome.Status == ForegroundCenterStatus.Success);
            AssertTrue(outcome.TargetWindow == new IntPtr(7));
            AssertTrue(fake.RestoreCalls == 1);
            AssertTrue(fake.MoveCalls == 1);
            Equal(560, fake.LastTarget.Left);
            Equal(220, fake.LastTarget.Top);
            Equal(800, fake.LastTarget.Width);
            Equal(600, fake.LastTarget.Height);
            Equal(800, outcome.BoundsAfter.Width);
            Equal(600, outcome.BoundsAfter.Height);
            EqualString("记事本", service.WindowTitle(new IntPtr(7)));
        }

        private static void ForegroundOwnWindowIsNotTouched()
        {
            FakeWindowSystem fake = ForegroundFake(WindowKind.OwnWindow);
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            ForegroundCenterOutcome outcome = service.CenterForegroundWindow(new IntPtr(99));
            AssertTrue(outcome.Status == ForegroundCenterStatus.OwnWindow);
            AssertTrue(fake.RestoreCalls == 0 && fake.MoveCalls == 0);
        }

        private static void ForegroundSystemShellIsNotTouched()
        {
            FakeWindowSystem fake = ForegroundFake(WindowKind.SystemShell);
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            ForegroundCenterOutcome outcome = service.CenterForegroundWindow(new IntPtr(99));
            AssertTrue(outcome.Status == ForegroundCenterStatus.SystemShell);
            AssertTrue(fake.RestoreCalls == 0 && fake.MoveCalls == 0);
        }

        private static void ForegroundNonAppWindowIsNotTouched()
        {
            FakeWindowSystem fake = ForegroundFake(WindowKind.NonAppWindow);
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            ForegroundCenterOutcome outcome = service.CenterForegroundWindow(new IntPtr(99));
            AssertTrue(outcome.Status == ForegroundCenterStatus.NotAppWindow);
            AssertTrue(fake.RestoreCalls == 0 && fake.MoveCalls == 0);
        }

        private static void MissingForegroundWindowIsNotTouched()
        {
            FakeWindowSystem fake = ForegroundFake(WindowKind.Missing);
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            ForegroundCenterOutcome outcome = service.CenterForegroundWindow(new IntPtr(99));
            AssertTrue(outcome.Status == ForegroundCenterStatus.NoForegroundWindow);
            AssertTrue(fake.RestoreCalls == 0 && fake.MoveCalls == 0);
        }

        private static void ForegroundPermissionDeniedIsExplicit()
        {
            FakeWindowSystem fake = ForegroundFake(WindowKind.AppWindow);
            fake.MoveFailure = WindowMoveFailure.AccessDenied;
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            ForegroundCenterOutcome outcome = service.CenterForegroundWindow(new IntPtr(99));
            AssertTrue(outcome.Status == ForegroundCenterStatus.PermissionDenied);
            AssertTrue(outcome.BoundsAfter.IsEmpty);
        }

        private static void ForegroundUnresponsiveWindowIsNotTouched()
        {
            FakeWindowSystem fake = ForegroundFake(WindowKind.AppWindow);
            fake.ResponsiveResult = false;
            WindowAdjustmentService service = new WindowAdjustmentService(fake);
            ForegroundCenterOutcome outcome = service.CenterForegroundWindow(new IntPtr(99));
            AssertTrue(outcome.Status == ForegroundCenterStatus.WindowUnavailable);
            AssertTrue(fake.RestoreCalls == 0 && fake.MoveCalls == 0);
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

        private static void EqualString(string expected, string actual)
        {
            if (expected != actual)
                throw new Exception("expected \"" + expected + "\", got \"" + actual + "\"");
        }
    }

    internal sealed class FakeWindowSystem : IWindowSystem
    {
        public readonly List<WindowSnapshot> Snapshots = new List<WindowSnapshot>();
        public bool ExistsResult = true;
        public bool ResponsiveResult = true;
        public WindowMoveFailure MoveFailure = WindowMoveFailure.None;
        public Rectangle Bounds = new Rectangle(100, 120, 800, 600);
        public Rectangle Area = new Rectangle(0, 0, 1920, 1040);
        public int RestoreCalls;
        public int MoveCalls;
        public Rectangle LastTarget;
        public IntPtr ForegroundHandle = IntPtr.Zero;
        public WindowKind ForegroundKind = WindowKind.AppWindow;
        public string Title = "";

        public IList<WindowSnapshot> EnumerateWindows(IntPtr ownWindow)
        {
            return Snapshots;
        }

        public IntPtr ForegroundWindow()
        {
            return ForegroundHandle;
        }

        public WindowKind ClassifyWindow(IntPtr window, IntPtr ownWindow)
        {
            if (window == IntPtr.Zero) return WindowKind.Missing;
            return window == ForegroundHandle ? ForegroundKind : WindowKind.Missing;
        }

        public string WindowTitle(IntPtr window)
        {
            return Title;
        }

        public Rectangle WorkArea(IntPtr window)
        {
            return Area;
        }

        public bool Exists(IntPtr window)
        {
            return ExistsResult;
        }

        public bool IsResponsive(IntPtr window)
        {
            return ResponsiveResult;
        }

        public Rectangle WindowBounds(IntPtr window)
        {
            return Bounds;
        }

        public void RestoreForAction(IntPtr window)
        {
            RestoreCalls++;
        }

        public WindowMoveResult Move(IntPtr window, Rectangle target)
        {
            MoveCalls++;
            LastTarget = target;
            if (MoveFailure != WindowMoveFailure.None)
                return new WindowMoveResult(false, MoveFailure);
            Bounds = target;
            return new WindowMoveResult(true, WindowMoveFailure.None);
        }
    }
}
