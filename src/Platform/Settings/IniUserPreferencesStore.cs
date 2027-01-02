using System;
using System.IO;
using System.Text;
using WindowResizer.Application.Ports;

namespace WindowResizer.Platform.Settings
{
    internal sealed class IniUserPreferencesStore : IUserPreferencesStore
    {
        private const string CenterKey = "centerAfterResize";
        private const string HotKeyKey = "centerHotKey";
        private const string TrayHintKey = "trayHintShown";
        private readonly string settingsPath;

        public IniUserPreferencesStore()
            : this(DefaultSettingsPath())
        {
        }

        internal IniUserPreferencesStore(string settingsPath)
        {
            if (string.IsNullOrEmpty(settingsPath))
                throw new ArgumentException("A settings path is required.", "settingsPath");
            this.settingsPath = settingsPath;
        }

        private static string DefaultSettingsPath()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
                throw new InvalidOperationException("The local application data folder is unavailable.");
            return Path.Combine(Path.Combine(root, "WindowResizer"), "settings.ini");
        }

        public StoredUserPreferences Load()
        {
            StoredUserPreferences preferences = new StoredUserPreferences();
            try
            {
                if (!File.Exists(settingsPath)) return preferences;
                foreach (string raw in File.ReadAllLines(settingsPath, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int equals = line.IndexOf('=');
                    if (equals <= 0) continue;
                    string key = line.Substring(0, equals).Trim();
                    string value = line.Substring(equals + 1).Trim();
                    if (string.Equals(key, CenterKey, StringComparison.OrdinalIgnoreCase))
                        preferences.CenterAfterResize = value == "1" ||
                            string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                    else if (string.Equals(key, HotKeyKey, StringComparison.OrdinalIgnoreCase))
                        preferences.CenterHotKey = value;
                    else if (string.Equals(key, TrayHintKey, StringComparison.OrdinalIgnoreCase))
                        preferences.TrayHintShown = value == "1" ||
                            string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return preferences;
        }

        public void Save(StoredUserPreferences preferences)
        {
            if (preferences == null) throw new ArgumentNullException("preferences");
            string directory = Path.GetDirectoryName(settingsPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            string tempPath = settingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                StringBuilder content = new StringBuilder();
                content.Append(CenterKey + "=" + (preferences.CenterAfterResize ? "true" : "false") + Environment.NewLine);
                if (!string.IsNullOrEmpty(preferences.CenterHotKey))
                    content.Append(HotKeyKey + "=" + preferences.CenterHotKey + Environment.NewLine);
                content.Append(TrayHintKey + "=" + (preferences.TrayHintShown ? "true" : "false") + Environment.NewLine);
                File.WriteAllText(tempPath, content.ToString(), new UTF8Encoding(false));
                if (File.Exists(settingsPath))
                    File.Replace(tempPath, settingsPath, null);
                else
                    File.Move(tempPath, settingsPath);
            }
            finally
            {
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
