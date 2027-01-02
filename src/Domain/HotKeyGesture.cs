using System;
using System.Collections.Generic;

namespace WindowResizer.Domain
{
    [Flags]
    internal enum HotKeyModifiers
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Windows = 8
    }

    // 全局快捷键组合：至少包含 Ctrl / Alt / Win 之一，并带一个普通触发键。
    internal struct HotKeyGesture : IEquatable<HotKeyGesture>
    {
        private readonly HotKeyModifiers modifiers;
        private readonly int keyCode;

        private HotKeyGesture(HotKeyModifiers modifiers, int keyCode)
        {
            this.modifiers = modifiers;
            this.keyCode = keyCode;
        }

        public HotKeyModifiers Modifiers { get { return modifiers; } }

        // Windows 虚拟键码；仅接受 IsAllowedKey 允许的触发键。
        public int KeyCode { get { return keyCode; } }

        public bool IsEmpty { get { return keyCode == 0; } }

        public static bool TryCreate(HotKeyModifiers modifiers, int keyCode, out HotKeyGesture gesture)
        {
            gesture = default(HotKeyGesture);
            modifiers &= HotKeyModifiers.Alt | HotKeyModifiers.Control |
                HotKeyModifiers.Shift | HotKeyModifiers.Windows;
            if ((modifiers & (HotKeyModifiers.Control | HotKeyModifiers.Alt | HotKeyModifiers.Windows)) == 0)
                return false;
            if (!IsAllowedKey(keyCode)) return false;
            gesture = new HotKeyGesture(modifiers, keyCode);
            return true;
        }

        public static bool TryParse(string text, out HotKeyGesture gesture)
        {
            gesture = default(HotKeyGesture);
            if (string.IsNullOrEmpty(text)) return false;
            string[] parts = text.Trim().Split('+');
            if (parts.Length < 2) return false;
            HotKeyModifiers modifiers = HotKeyModifiers.None;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                HotKeyModifiers modifier;
                if (!TryParseModifier(parts[i].Trim(), out modifier)) return false;
                if ((modifiers & modifier) != 0) return false;
                modifiers |= modifier;
            }
            int keyCode;
            if (!TryParseKey(parts[parts.Length - 1].Trim(), out keyCode)) return false;
            return TryCreate(modifiers, keyCode, out gesture);
        }

        public string Display
        {
            get
            {
                if (keyCode == 0) return "";
                List<string> parts = new List<string>();
                if ((modifiers & HotKeyModifiers.Control) != 0) parts.Add("Ctrl");
                if ((modifiers & HotKeyModifiers.Alt) != 0) parts.Add("Alt");
                if ((modifiers & HotKeyModifiers.Shift) != 0) parts.Add("Shift");
                if ((modifiers & HotKeyModifiers.Windows) != 0) parts.Add("Win");
                parts.Add(KeyName(keyCode));
                return string.Join("+", parts.ToArray());
            }
        }

        public override string ToString()
        {
            return Display;
        }

        public bool Equals(HotKeyGesture other)
        {
            return modifiers == other.modifiers && keyCode == other.keyCode;
        }

        public override bool Equals(object obj)
        {
            return obj is HotKeyGesture && Equals((HotKeyGesture)obj);
        }

        public override int GetHashCode()
        {
            return ((int)modifiers * 397) ^ keyCode;
        }

        public static bool IsAllowedKey(int keyCode)
        {
            if (keyCode >= 0x30 && keyCode <= 0x39) return true;
            if (keyCode >= 0x41 && keyCode <= 0x5A) return true;
            if (keyCode >= 0x70 && keyCode <= 0x87) return true;
            switch (keyCode)
            {
                case 0x20:
                case 0x21:
                case 0x22:
                case 0x23:
                case 0x24:
                case 0x25:
                case 0x26:
                case 0x27:
                case 0x28:
                case 0x2D:
                case 0x2E:
                    return true;
            }
            return false;
        }

        public static string KeyName(int keyCode)
        {
            if (keyCode >= 0x30 && keyCode <= 0x39) return ((char)keyCode).ToString();
            if (keyCode >= 0x41 && keyCode <= 0x5A) return ((char)keyCode).ToString();
            if (keyCode >= 0x70 && keyCode <= 0x87) return "F" + (keyCode - 0x70 + 1);
            switch (keyCode)
            {
                case 0x20: return "Space";
                case 0x21: return "PageUp";
                case 0x22: return "PageDown";
                case 0x23: return "End";
                case 0x24: return "Home";
                case 0x25: return "Left";
                case 0x26: return "Up";
                case 0x27: return "Right";
                case 0x28: return "Down";
                case 0x2D: return "Insert";
                case 0x2E: return "Delete";
            }
            return "";
        }

        private static bool TryParseKey(string token, out int keyCode)
        {
            keyCode = 0;
            if (token.Length == 1)
            {
                char c = char.ToUpperInvariant(token[0]);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                {
                    keyCode = c;
                    return true;
                }
                return false;
            }
            if (token.Length >= 2 && token.Length <= 3 &&
                (token[0] == 'F' || token[0] == 'f'))
            {
                int number;
                if (!int.TryParse(token.Substring(1), out number) || number < 1 || number > 24) return false;
                keyCode = 0x70 + number - 1;
                return true;
            }
            string[] names = { "Space", "PageUp", "PageDown", "End", "Home", "Left", "Up", "Right", "Down", "Insert", "Delete" };
            int[] codes = { 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E };
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(token, names[i], StringComparison.OrdinalIgnoreCase))
                {
                    keyCode = codes[i];
                    return true;
                }
            }
            return false;
        }

        private static bool TryParseModifier(string token, out HotKeyModifiers modifier)
        {
            modifier = HotKeyModifiers.None;
            if (string.Equals(token, "Ctrl", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "Control", StringComparison.OrdinalIgnoreCase))
            {
                modifier = HotKeyModifiers.Control;
                return true;
            }
            if (string.Equals(token, "Alt", StringComparison.OrdinalIgnoreCase))
            {
                modifier = HotKeyModifiers.Alt;
                return true;
            }
            if (string.Equals(token, "Shift", StringComparison.OrdinalIgnoreCase))
            {
                modifier = HotKeyModifiers.Shift;
                return true;
            }
            if (string.Equals(token, "Win", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "Windows", StringComparison.OrdinalIgnoreCase))
            {
                modifier = HotKeyModifiers.Windows;
                return true;
            }
            return false;
        }
    }
}
