using System;
using WindowResizer.Application.Ports;
using WindowResizer.Domain;

namespace WindowResizer.Application.Preferences
{
    internal sealed class UserPreferences
    {
        private readonly IUserPreferencesStore store;
        private bool centerAfterResize;
        private HotKeyGesture? centerHotKey;
        private bool trayHintShown;

        public UserPreferences(IUserPreferencesStore store)
        {
            if (store == null) throw new ArgumentNullException("store");
            this.store = store;
            StoredUserPreferences loaded = store.Load();
            if (loaded == null) loaded = new StoredUserPreferences();
            centerAfterResize = loaded.CenterAfterResize;
            HotKeyGesture parsed;
            if (!string.IsNullOrEmpty(loaded.CenterHotKey) &&
                HotKeyGesture.TryParse(loaded.CenterHotKey, out parsed))
                centerHotKey = parsed;
            trayHintShown = loaded.TrayHintShown;
        }

        public bool CenterAfterResize { get { return centerAfterResize; } }

        public HotKeyGesture? CenterHotKey { get { return centerHotKey; } }

        public bool TrayHintShown { get { return trayHintShown; } }

        public void SetCenterAfterResize(bool enabled)
        {
            centerAfterResize = enabled;
            Persist();
        }

        public void SetCenterHotKey(HotKeyGesture? gesture)
        {
            centerHotKey = gesture;
            Persist();
        }

        public void MarkTrayHintShown()
        {
            trayHintShown = true;
            Persist();
        }

        private void Persist()
        {
            StoredUserPreferences data = new StoredUserPreferences();
            data.CenterAfterResize = centerAfterResize;
            data.CenterHotKey = centerHotKey.HasValue ? centerHotKey.Value.Display : "";
            data.TrayHintShown = trayHintShown;
            store.Save(data);
        }
    }
}
