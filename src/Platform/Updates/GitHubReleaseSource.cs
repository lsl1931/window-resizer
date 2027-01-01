using System.IO;
using System.Net;
using System.Text;
using WindowResizer.Application.Ports;
using WindowResizer.Application.Updating;

namespace WindowResizer.Platform.Updates
{
    internal sealed class GitHubReleaseSource : IReleaseSource
    {
        private const string LatestReleaseUrl =
            "https://api.github.com/repos/lsl1931/window-resizer/releases/latest";
        private readonly string currentVersion;
        private readonly GitHubWebReleaseFallback webFallback;

        public GitHubReleaseSource(UpdateSettings settings)
        {
            currentVersion = settings.CurrentVersion;
            webFallback = new GitHubWebReleaseFallback(settings.RepositoryPath,
                settings.AssetNamePrefix, settings.CurrentVersion);
        }

        public ReleaseInfo FetchLatest()
        {
            try
            {
                ReleaseInfo parsed = FetchFromApi();
                if (parsed != null) return parsed;
                return webFallback.FetchLatest();
            }
            catch (WebException ex)
            {
                bool canFallback = CanFallback(ex);
                if (ex.Response != null) ex.Response.Close();
                if (!canFallback) throw;
                return webFallback.FetchLatest();
            }
        }

        private ReleaseInfo FetchFromApi()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(LatestReleaseUrl);
            request.Method = "GET";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.UserAgent = "WindowResizer/" + currentVersion;
            request.Accept = "application/vnd.github+json";
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                return GitHubReleaseJson.Parse(reader.ReadToEnd());
            }
        }

        private static bool CanFallback(WebException exception)
        {
            HttpWebResponse response = exception.Response as HttpWebResponse;
            if (response == null) return false;
            int status = (int)response.StatusCode;
            return status == 403 || status == 429 || (status >= 500 && status <= 599);
        }
    }
}
