namespace WindowResizer.Application.Ports
{
    // 平台层向已有实例投递、界面层在窗口过程里识别的约定。
    internal static class SingleInstanceProtocol
    {
        public const string MutexName = "Local\\WindowResizer.SingleInstance";
        public const string MainWindowTitle = "窗口分辨率助手";
        public const int ShowMainWindowMessage = 0x8001;
    }
}
