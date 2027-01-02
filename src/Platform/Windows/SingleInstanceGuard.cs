using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace WindowResizer.Platform.Windows
{
    // 同一用户会话内只允许一个实例；后启动的实例通知已有实例显示主界面后退出。
    internal sealed class SingleInstanceGuard : IDisposable
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

        private readonly Mutex mutex;
        private readonly bool isFirst;
        private bool disposed;

        private SingleInstanceGuard(Mutex mutex, bool isFirst)
        {
            this.mutex = mutex;
            this.isFirst = isFirst;
        }

        public bool IsFirstInstance { get { return isFirst; } }

        public static SingleInstanceGuard Acquire(string mutexName)
        {
            if (string.IsNullOrEmpty(mutexName))
                throw new ArgumentException("A mutex name is required.", "mutexName");
            bool createdNew;
            Mutex mutex = new Mutex(true, mutexName, out createdNew);
            return new SingleInstanceGuard(mutex, createdNew);
        }

        public static bool TryActivateExisting(string windowTitle, int showMessage)
        {
            IntPtr existing = FindWindow(null, windowTitle);
            if (existing == IntPtr.Zero) return false;
            return PostMessage(existing, (uint)showMessage, IntPtr.Zero, IntPtr.Zero);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (isFirst)
            {
                try { mutex.ReleaseMutex(); }
                catch (ApplicationException) { }
            }
            mutex.Close();
        }
    }
}
