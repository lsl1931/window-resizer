namespace WindowResizer.Application.Ports
{
    internal sealed class StoredUserPreferences
    {
        public bool CenterAfterResize;
        public string CenterHotKey = "";
        public bool TrayHintShown;
    }

    internal interface IUserPreferencesStore
    {
        StoredUserPreferences Load();
        void Save(StoredUserPreferences preferences);
    }
}
