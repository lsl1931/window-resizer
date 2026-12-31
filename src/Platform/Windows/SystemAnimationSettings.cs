using System;
using System.Runtime.InteropServices;

namespace WindowResizer.Platform.Windows
{
    internal sealed class SystemAnimationSettings
    {
        private const int SPI_GETCLIENTAREAANIMATION = 0x1042;

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(int action, int param, ref bool value, int winIni);

        private int cachedAt;
        private bool cachedEnabled = true;

        public bool AnimationsEnabled()
        {
            int now = Environment.TickCount;
            if (now - cachedAt < 1000 && cachedAt != 0) return cachedEnabled;
            bool value = true;
            try
            {
                if (SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, ref value, 0))
                    cachedEnabled = value;
            }
            catch { }
            cachedAt = now;
            return cachedEnabled;
        }
    }
}
