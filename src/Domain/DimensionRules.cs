namespace WindowResizer.Domain
{
    internal static class DimensionRules
    {
        public const int Minimum = 1;
        public const int Maximum = 10000;

        public static bool TryParse(string text, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string trimmed = text.Trim();
            if (trimmed.Length == 0) return false;
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (trimmed[i] < '0' || trimmed[i] > '9') return false;
            }
            return int.TryParse(trimmed, out value) && value >= Minimum && value <= Maximum;
        }
    }
}
