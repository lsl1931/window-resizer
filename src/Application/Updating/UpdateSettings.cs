namespace WindowResizer.Application.Updating
{
    internal sealed class UpdateSettings
    {
        public readonly string CurrentVersion;
        public readonly string RepositoryPath;
        public readonly string AssetNamePrefix;
        public readonly string InstallDirectory;
        public readonly string RestartExecutablePath;

        public UpdateSettings(string currentVersion, string repositoryPath, string assetNamePrefix,
            string installDirectory, string restartExecutablePath)
        {
            CurrentVersion = currentVersion;
            RepositoryPath = repositoryPath;
            AssetNamePrefix = assetNamePrefix;
            InstallDirectory = installDirectory;
            RestartExecutablePath = restartExecutablePath;
        }
    }
}
