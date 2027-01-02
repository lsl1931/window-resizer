#if !TEST
using System;
using System.IO;
using WindowResizer;
using WindowResizer.Application.Ports;
using WindowResizer.Application.Preferences;
using WindowResizer.Application.Updating;
using WindowResizer.Application.WindowAdjustment;
using WindowResizer.Platform.Settings;
using WindowResizer.Platform.Updates;
using WindowResizer.Platform.Windows;
using FormsApplication = System.Windows.Forms.Application;

namespace WindowResizer.Host
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Win32WindowSystem.EnableDpiAwareness();
            FormsApplication.EnableVisualStyles();
            FormsApplication.SetCompatibleTextRenderingDefault(false);

            SystemAnimationSettings animationSettings = new SystemAnimationSettings();
            MotionSettings.UseProvider(animationSettings.AnimationsEnabled);

            IWindowSystem windowSystem = new Win32WindowSystem();
            WindowAdjustmentService windowService = new WindowAdjustmentService(windowSystem);
            IWindowIconSource iconSource = new ShellIconCache();

            string executablePath = FormsApplication.ExecutablePath;
            UpdateSettings settings = new UpdateSettings(BuildInfo.CurrentVersion,
                "/lsl1931/window-resizer", "WindowResizer-Setup-",
                Path.GetDirectoryName(executablePath), executablePath);
            UpdateService updateService = new UpdateService(settings,
                new GitHubReleaseSource(settings),
                new HttpUpdateDownloader(settings.CurrentVersion),
                new Sha256FileHasher(),
                new PowerShellUpdateInstaller(settings.InstallDirectory, settings.RestartExecutablePath));
            UserPreferences preferences = new UserPreferences(new IniUserPreferencesStore());

            using (SingleInstanceGuard guard = SingleInstanceGuard.Acquire(SingleInstanceProtocol.MutexName))
            {
                if (!guard.IsFirstInstance)
                {
                    SingleInstanceGuard.TryActivateExisting(SingleInstanceProtocol.MainWindowTitle,
                        SingleInstanceProtocol.ShowMainWindowMessage);
                    return;
                }
                using (Win32GlobalHotKey globalHotKey = new Win32GlobalHotKey())
                {
                    FormsApplication.Run(new MainForm(windowService, iconSource, updateService,
                        preferences, globalHotKey));
                }
            }
        }
    }
}
#endif
