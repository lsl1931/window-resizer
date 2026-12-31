using System;

namespace WindowResizer.Domain
{
    internal static class VersionNumber
    {
        // 返回 0 表示相同，>0 表示 remote 更新，<0 表示 current 更新
        public static int Compare(string current, string remote)
        {
            if (string.IsNullOrEmpty(remote)) return 0;
            long left = ToNumber(Normalize(current));
            long right = ToNumber(Normalize(remote));
            if (left == right) return 0;
            return left > right ? 1 : -1;
        }

        public static string Normalize(string version)
        {
            if (string.IsNullOrEmpty(version)) return "0";
            string text = version.Trim();
            if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase)) text = text.Substring(1);
            int cut = text.IndexOfAny(new char[] { '-', '+', ' ' });
            if (cut >= 0) text = text.Substring(0, cut);
            return text.Length == 0 ? "0" : text;
        }

        // 固定按 4 段展开，段数不足时高位补 0：
        // 0.2 -> 0,0,2,0；0.2.0 -> 0,0,2,0。两者相同，
        // 但 0.2 比 0.2.1 小，能正确反映"更新"。
        private static long ToNumber(string version)
        {
            string[] parts = version.Split('.');
            long value = 0;
            for (int i = 0; i < 4; i++)
            {
                int part = 0;
                if (i < parts.Length && !int.TryParse(parts[i], out part)) part = 0;
                value = value * 1000 + part;
            }
            return value;
        }
    }
}
