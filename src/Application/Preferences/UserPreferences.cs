using System;
using WindowResizer.Application.Ports;

namespace WindowResizer.Application.Preferences
{
    internal sealed class UserPreferences
    {
        private readonly IUserPreferencesStore store;

        public UserPreferences(IUserPreferencesStore store)
        {
            if (store == null) throw new ArgumentNullException("store");
            this.store = store;
            CenterAfterResize = store.LoadCenterAfterResize();
        }

        public bool CenterAfterResize { get; private set; }

        public void SetCenterAfterResize(bool enabled)
        {
            CenterAfterResize = enabled;
            store.SaveCenterAfterResize(enabled);
        }
    }
}
