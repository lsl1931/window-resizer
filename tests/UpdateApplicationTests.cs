using System;
using WindowResizer.Application.Ports;
using WindowResizer.Application.Updating;
using WindowResizer.Domain;

namespace WindowResizerUpdateTests
{
    internal static class Program
    {
        private const string RepositoryPath = "/lsl1931/window-resizer";
        private const string AssetPrefix = "WindowResizer-Setup-";
        private const string GoodDigest =
            "14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06";
        private static int failures;

        [STAThread]
        private static int Main()
        {
            Run("更新业务：相同或更旧版本视为已最新", SameOrOlderIsUpToDate);
            Run("更新业务：远端版本更高时发现更新", NewerVersionIsAvailable);
            Run("更新业务：缺少官方安装包时不提供更新", MissingPackageIsReported);
            Run("更新业务：响应无法读取时明确标识", UnreadableReleaseIsReported);
            Run("更新业务：下载摘要匹配才算成功", DownloadWithMatchingDigestSucceeds);
            Run("更新业务：摘要不匹配取消安装", DownloadWithWrongDigestFails);
            Run("更新业务：校验成功后交给安装器", VerifiedDownloadIsPassedToInstaller);
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void SameOrOlderIsUpToDate()
        {
            FakeReleaseSource source = new FakeReleaseSource();
            source.Result = Release("v0.2.4", GoodDigest);
            UpdateService service = Service(source, new FakeDownloader(), new FakeHasher(), new FakeInstaller());
            AssertTrue(service.CheckForUpdate().Status == UpdateCheckStatus.UpToDate);

            source.Result = Release("v0.2.3", GoodDigest);
            AssertTrue(service.CheckForUpdate().Status == UpdateCheckStatus.UpToDate);
        }

        private static void NewerVersionIsAvailable()
        {
            FakeReleaseSource source = new FakeReleaseSource();
            source.Result = Release("v0.3.0", GoodDigest);
            UpdateService service = Service(source, new FakeDownloader(), new FakeHasher(), new FakeInstaller());
            UpdateCheckResult result = service.CheckForUpdate();
            AssertTrue(result.Status == UpdateCheckStatus.UpdateAvailable);
            AssertTrue(result.Tag == "v0.3.0");
            AssertTrue(result.Package != null);
            AssertTrue(result.Package.FileName == "WindowResizer-Setup-0.3.0.exe");
        }

        private static void MissingPackageIsReported()
        {
            FakeReleaseSource source = new FakeReleaseSource();
            source.Result = Release("v0.3.0", GoodDigest, false);
            UpdateService service = Service(source, new FakeDownloader(), new FakeHasher(), new FakeInstaller());
            UpdateCheckResult result = service.CheckForUpdate();
            AssertTrue(result.Status == UpdateCheckStatus.NoPackage);
            AssertTrue(result.Tag == "v0.3.0");
        }

        private static void UnreadableReleaseIsReported()
        {
            FakeReleaseSource source = new FakeReleaseSource();
            source.Result = null;
            UpdateService service = Service(source, new FakeDownloader(), new FakeHasher(), new FakeInstaller());
            AssertTrue(service.CheckForUpdate().Status == UpdateCheckStatus.Unreadable);
        }

        private static void DownloadWithMatchingDigestSucceeds()
        {
            FakeDownloader downloader = new FakeDownloader();
            FakeHasher hasher = new FakeHasher();
            UpdateService service = Service(ReleaseSource("v0.3.0"), downloader, hasher, new FakeInstaller());
            UpdateCheckResult update = service.CheckForUpdate();
            UpdateDownloadResult result = service.DownloadAndVerify(update, null);

            AssertTrue(result.Success);
            AssertTrue(result.InstallerPath == downloader.ResultPath);
            AssertTrue(downloader.RequestedUrl == update.Package.DownloadUrl);
            AssertTrue(downloader.FileName == update.Package.FileName);
        }

        private static void DownloadWithWrongDigestFails()
        {
            FakeDownloader downloader = new FakeDownloader();
            FakeHasher hasher = new FakeHasher();
            hasher.Result = new string('0', 64);
            UpdateService service = Service(ReleaseSource("v0.3.0"), downloader, hasher, new FakeInstaller());
            UpdateCheckResult update = service.CheckForUpdate();
            UpdateDownloadResult result = service.DownloadAndVerify(update, null);

            AssertTrue(!result.Success);
            AssertTrue(result.InstallerPath == null);
            AssertTrue(result.ErrorMessage.Contains("校验失败"));
        }

        private static void VerifiedDownloadIsPassedToInstaller()
        {
            FakeInstaller installer = new FakeInstaller();
            UpdateService service = Service(ReleaseSource("v0.3.0"), new FakeDownloader(),
                new FakeHasher(), installer);
            service.StartInstall("C:\\Temp\\WindowResizer-Setup-0.3.0.exe");
            AssertTrue(installer.Calls == 1);
            AssertTrue(installer.InstallerPath == "C:\\Temp\\WindowResizer-Setup-0.3.0.exe");
        }

        private static FakeReleaseSource ReleaseSource(string tag)
        {
            FakeReleaseSource source = new FakeReleaseSource();
            source.Result = Release(tag, GoodDigest);
            return source;
        }

        private static ReleaseInfo Release(string tag, string digest, bool includeAsset = true)
        {
            ReleaseAssetCandidate[] assets = new ReleaseAssetCandidate[0];
            if (includeAsset)
            {
                string version = tag.StartsWith("v") ? tag.Substring(1) : tag;
                string fileName = AssetPrefix + version + ".exe";
                string url = "https://github.com" + RepositoryPath + "/releases/download/" +
                    tag + "/" + fileName;
                assets = new ReleaseAssetCandidate[]
                {
                    new ReleaseAssetCandidate(fileName, url, "sha256:" + digest)
                };
            }
            return new ReleaseInfo(tag, "更新说明", assets);
        }

        private static UpdateService Service(IReleaseSource source, IUpdateDownloader downloader,
            IFileHasher hasher, IUpdateInstaller installer)
        {
            UpdateSettings settings = new UpdateSettings("0.2.4", RepositoryPath, AssetPrefix,
                "C:\\Apps\\WR", "C:\\Apps\\WR\\WindowResizer.exe");
            return new UpdateService(settings, source, downloader, hasher, installer);
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine("FAIL " + name + ": " + ex.Message);
            }
        }

        private static void AssertTrue(bool condition)
        {
            if (!condition) throw new Exception("assertion failed");
        }
    }

    internal sealed class FakeReleaseSource : IReleaseSource
    {
        public ReleaseInfo Result;

        public ReleaseInfo FetchLatest()
        {
            return Result;
        }
    }

    internal sealed class FakeDownloader : IUpdateDownloader
    {
        public string ResultPath = "C:\\Temp\\WindowResizer-Setup-0.3.0.exe";
        public string RequestedUrl;
        public string FileName;

        public string Download(string downloadUrl, string fileName, Action<long, long> onProgress)
        {
            RequestedUrl = downloadUrl;
            FileName = fileName;
            return ResultPath;
        }
    }

    internal sealed class FakeHasher : IFileHasher
    {
        public string Result =
            "14c04259ad03340dfb4805e08b6c984f2342b785c7fe715b4f079d841f723a06";

        public string ComputeSha256Hex(string filePath)
        {
            return Result;
        }
    }

    internal sealed class FakeInstaller : IUpdateInstaller
    {
        public int Calls;
        public string InstallerPath;

        public void StartInstall(string installerPath)
        {
            Calls++;
            InstallerPath = installerPath;
        }
    }
}
