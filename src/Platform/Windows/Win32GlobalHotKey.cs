using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WindowResizer.Application.Ports;
using WindowResizer.Domain;

namespace WindowResizer.Platform.Windows
{
    // 用一个消息专用窗口接收 WM_HOTKEY；录入按键时临时安装低级键盘钩子，录完立即拆除。
    internal sealed class Win32GlobalHotKey : IGlobalHotKey
    {
        private const int WM_HOTKEY = 0x0312;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WH_KEYBOARD_LL = 13;
        private const int HotKeyId = 0x5752;
        private const int ErrorHotKeyAlreadyRegistered = 1409;
        private const uint MOD_ALT = 0x1;
        private const uint MOD_CONTROL = 0x2;
        private const uint MOD_SHIFT = 0x4;
        private const uint MOD_WIN = 0x8;
        private const uint MOD_NOREPEAT = 0x4000;
        private const int HWND_MESSAGE = -3;
        private const int VK_ESCAPE = 0x1B;

        private sealed class MessageSink : NativeWindow
        {
            private readonly Win32GlobalHotKey owner;

            public MessageSink(Win32GlobalHotKey owner)
            {
                this.owner = owner;
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_HOTKEY && m.WParam.ToInt64() == HotKeyId)
                {
                    owner.RaisePressed();
                    return;
                }
                base.WndProc(ref m);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private readonly MessageSink sink;
        private bool registered;
        private IntPtr hookHandle;
        private LowLevelKeyboardProc hookProc;
        private bool capturing;
        private readonly bool[] modifierState = new bool[256];
        private bool restartingFromHook;
        private bool disposed;

        public event EventHandler Pressed;
        public event EventHandler<HotKeyCaptureEventArgs> CaptureCompleted;

        public Win32GlobalHotKey()
        {
            sink = new MessageSink(this);
            CreateParams parameters = new CreateParams();
            parameters.Caption = "WindowResizerHotKeySink";
            parameters.Parent = new IntPtr(HWND_MESSAGE);
            sink.CreateHandle(parameters);
        }

        public HotKeyRegistrationStatus Register(HotKeyGesture gesture)
        {
            if (disposed || sink.Handle == IntPtr.Zero) return HotKeyRegistrationStatus.Failed;
            if (registered) Unregister();
            uint modifiers = MOD_NOREPEAT;
            if ((gesture.Modifiers & HotKeyModifiers.Alt) != 0) modifiers |= MOD_ALT;
            if ((gesture.Modifiers & HotKeyModifiers.Control) != 0) modifiers |= MOD_CONTROL;
            if ((gesture.Modifiers & HotKeyModifiers.Shift) != 0) modifiers |= MOD_SHIFT;
            if ((gesture.Modifiers & HotKeyModifiers.Windows) != 0) modifiers |= MOD_WIN;
            if (!RegisterHotKey(sink.Handle, HotKeyId, modifiers, (uint)gesture.KeyCode))
            {
                int error = Marshal.GetLastWin32Error();
                return error == ErrorHotKeyAlreadyRegistered
                    ? HotKeyRegistrationStatus.Occupied
                    : HotKeyRegistrationStatus.Failed;
            }
            registered = true;
            return HotKeyRegistrationStatus.Success;
        }

        public void Unregister()
        {
            if (!registered) return;
            registered = false;
            try { UnregisterHotKey(sink.Handle, HotKeyId); }
            catch { }
        }

        public bool BeginCapture()
        {
            if (disposed) return false;
            if (capturing) return true;
            hookProc = LowLevelHook;
            hookHandle = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, GetModuleHandle(null), 0);
            capturing = hookHandle != IntPtr.Zero;
            // 从钩子回调里重启录制时，用户仍按着的修饰键不会再次触发按下事件，必须保留已跟踪的状态。
            if (capturing)
            {
                if (!restartingFromHook) ResetModifierState();
            }
            else
            {
                hookProc = null;
            }
            return capturing;
        }

        public void EndCapture()
        {
            if (!capturing)
            {
                hookHandle = IntPtr.Zero;
                return;
            }
            capturing = false;
            IntPtr handle = hookHandle;
            hookHandle = IntPtr.Zero;
            hookProc = null;
            if (handle != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(handle); }
                catch { }
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            EndCapture();
            Unregister();
            try
            {
                if (sink.Handle != IntPtr.Zero) sink.DestroyHandle();
            }
            catch { }
        }

        private IntPtr LowLevelHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && capturing)
            {
                int message = wParam.ToInt32();
                if (message == WM_KEYDOWN || message == WM_SYSKEYDOWN ||
                    message == WM_KEYUP || message == WM_SYSKEYUP)
                {
                    KBDLLHOOKSTRUCT data = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(
                        lParam, typeof(KBDLLHOOKSTRUCT));
                    ProcessCapturedKeyMessage(message, (int)data.vkCode);
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(hookHandle, nCode, wParam, lParam);
        }

        // 录制期间由钩子吞掉按键，系统不会更新按键的异步状态，所以修饰键必须在这里自己跟踪。
        private void ProcessCapturedKeyMessage(int message, int keyCode)
        {
            bool isDown = message == WM_KEYDOWN || message == WM_SYSKEYDOWN;
            bool isUp = message == WM_KEYUP || message == WM_SYSKEYUP;
            if (!isDown && !isUp) return;
            int canonical = CanonicalModifier(keyCode);
            if (canonical != 0)
            {
                modifierState[canonical] = isDown;
                return;
            }
            if (!isDown) return;
            if (keyCode == VK_ESCAPE)
            {
                EndCapture();
                restartingFromHook = true;
                try { RaiseCaptureResult(new HotKeyCaptureEventArgs(true, HotKeyModifiers.None, keyCode)); }
                finally { restartingFromHook = false; }
                return;
            }
            HotKeyModifiers modifiers = TrackedModifiers();
            EndCapture();
            restartingFromHook = true;
            try { RaiseCaptureResult(new HotKeyCaptureEventArgs(false, modifiers, keyCode)); }
            finally { restartingFromHook = false; }
        }

#if TEST
        internal void BeginCaptureForTest()
        {
            capturing = true;
            for (int i = 0; i < modifierState.Length; i++) modifierState[i] = false;
        }

        internal void SimulateKeyEventForTest(int message, int keyCode)
        {
            ProcessCapturedKeyMessage(message, keyCode);
        }
#endif

        private void RaisePressed()
        {
            EventHandler handler = Pressed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void RaiseCaptureCompleted(HotKeyCaptureEventArgs args)
        {
            EventHandler<HotKeyCaptureEventArgs> handler = CaptureCompleted;
            if (handler != null) handler(this, args);
        }

        private void RaiseCaptureResult(HotKeyCaptureEventArgs args)
        {
            try { RaiseCaptureCompleted(args); }
            catch { }
        }

        private void ResetModifierState()
        {
            for (int i = 0; i < modifierState.Length; i++) modifierState[i] = false;
            modifierState[0x10] = IsKeyDown(0x10);
            modifierState[0x11] = IsKeyDown(0x11);
            modifierState[0x12] = IsKeyDown(0x12);
            modifierState[0x5B] = IsKeyDown(0x5B);
            modifierState[0x5C] = IsKeyDown(0x5C);
        }

        private HotKeyModifiers TrackedModifiers()
        {
            HotKeyModifiers modifiers = HotKeyModifiers.None;
            if (modifierState[0x10]) modifiers |= HotKeyModifiers.Shift;
            if (modifierState[0x11]) modifiers |= HotKeyModifiers.Control;
            if (modifierState[0x12]) modifiers |= HotKeyModifiers.Alt;
            if (modifierState[0x5B] || modifierState[0x5C]) modifiers |= HotKeyModifiers.Windows;
            return modifiers;
        }

        private static int CanonicalModifier(int virtualKey)
        {
            if (virtualKey == 0x10 || virtualKey == 0xA0 || virtualKey == 0xA1) return 0x10;
            if (virtualKey == 0x11 || virtualKey == 0xA2 || virtualKey == 0xA3) return 0x11;
            if (virtualKey == 0x12 || virtualKey == 0xA4 || virtualKey == 0xA5) return 0x12;
            if (virtualKey == 0x5B || virtualKey == 0x5C) return virtualKey;
            return 0;
        }

        private static bool IsKeyDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

    }
}
