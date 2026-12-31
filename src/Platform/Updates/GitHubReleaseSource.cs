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

        public GitHubReleaseSource(string currentVersion)
        {
            this.currentVersion = currentVersion;
        }

        public ReleaseInfo FetchLatest()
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
    }
}
