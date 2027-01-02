using System;
using WindowResizer.Domain;

namespace WindowResizer.Application.Ports
{
    internal enum HotKeyRegistrationStatus
    {
        Success,
        Occupied,
        Failed
    }

    internal sealed class HotKeyCaptureEventArgs : EventArgs
    {
        public readonly bool Cancelled;
        public readonly HotKeyModifiers Modifiers;
        public readonly int KeyCode;

        public HotKeyCaptureEventArgs(bool cancelled, HotKeyModifiers modifiers, int keyCode)
        {
            Cancelled = cancelled;
            Modifiers = modifiers;
            KeyCode = keyCode;
        }
    }

    // 全局快捷键与按键录制的平台能力：成功注册后即使主窗口在后台也能收到按下事件。
    internal interface IGlobalHotKey : IDisposable
    {
        event EventHandler Pressed;
        event EventHandler<HotKeyCaptureEventArgs> CaptureCompleted;
        HotKeyRegistrationStatus Register(HotKeyGesture gesture);
        void Unregister();
        bool BeginCapture();
        void EndCapture();
    }
}
