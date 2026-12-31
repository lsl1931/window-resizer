using System;
using WindowResizer.Application.Ports;
using WindowResizer.Domain;

namespace WindowResizer.Application.Updating
{
    internal sealed class UpdateService
    {
        private readonly UpdateSettings settings;
        private readonly IReleaseSource releaseSource;
        private readonly IUpdateDownloader downloader;
        private readonly IFileHasher hasher;
        private readonly IUpdateInstaller installer;

        public UpdateService(UpdateSettings settings, IReleaseSource releaseSource,
            IUpdateDownloader downloader, IFileHasher hasher, IUpdateInstaller installer)
        {
            this.settings = settings;
            this.releaseSource = releaseSource;
            this.downloader = downloader;
            this.hasher = hasher;
            this.installer = installer;
        }

        public UpdateCheckResult CheckForUpdate()
        {
            ReleaseInfo release = releaseSource.FetchLatest();
            if (release == null || string.IsNullOrEmpty(release.Tag))
                return new UpdateCheckResult(UpdateCheckStatus.Unreadable, null, null, null);

            if (VersionNumber.Compare(settings.CurrentVersion, release.Tag) >= 0)
                return new UpdateCheckResult(UpdateCheckStatus.UpToDate, release.Tag, release.Notes, null);

            ReleasePackage package = ReleaseAssetPolicy.Select(release.Tag, release.Assets,
                settings.RepositoryPath, settings.AssetNamePrefix);
            if (package == null)
                return new UpdateCheckResult(UpdateCheckStatus.NoPackage, release.Tag, release.Notes, null);

            return new UpdateCheckResult(UpdateCheckStatus.UpdateAvailable,
                release.Tag, release.Notes, package);
        }

        public UpdateDownloadResult DownloadAndVerify(UpdateCheckResult update,
            Action<long, long> onProgress)
        {
            if (update == null || update.Package == null)
                return new UpdateDownloadResult(false, null, "未找到官方安装包");

            string installerPath = downloader.Download(update.Package.DownloadUrl,
                update.Package.FileName, onProgress);
            string actualSha = hasher.ComputeSha256Hex(installerPath);
            if (!string.Equals(actualSha, update.Package.Sha256Hex, StringComparison.OrdinalIgnoreCase))
                return new UpdateDownloadResult(false, null, "安装包校验失败（文件不完整），已取消安装");

            return new UpdateDownloadResult(true, installerPath, null);
        }

        public void StartInstall(string installerPath)
        {
            if (string.IsNullOrEmpty(installerPath))
                throw new InvalidOperationException("安装包尚未准备完成");
            installer.StartInstall(installerPath);
        }
    }
}
