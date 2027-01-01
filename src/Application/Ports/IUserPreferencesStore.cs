namespace WindowResizer.Application.Ports
{
    internal interface IUserPreferencesStore
    {
        bool LoadCenterAfterResize();
        void SaveCenterAfterResize(bool enabled);
    }
}
