using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using WindowResizer.Application.Updating;
using WindowResizer.Domain;

namespace WindowResizer.Platform.Updates
{
    internal sealed class GitHubWebReleaseFallback
    {
        private static readonly Regex SafeTag = new Regex(@"^v?\d+\.\d+\.\d+$",
            RegexOptions.CultureInvariant);
        private static readonly Regex Sha256Digest = new Regex(
            @"sha256:([0-9a-fA-F]{64})", RegexOptions.CultureInvariant);

        private readonly string repositoryPath;
        private readonly string assetNamePrefix;
        private readonly string currentVersion;

        public GitHubWebReleaseFallback(string repositoryPath, string assetNamePrefix,
            string currentVersion)
        {
            this.repositoryPath = repositoryPath;
            this.assetNamePrefix = assetNamePrefix;
            this.currentVersion = currentVersion;
        }

        public ReleaseInfo FetchLatest()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            string latestUrl = "https://github.com" + repositoryPath.TrimEnd('/') +
                "/releases/latest";
            string tag;
            using (HttpWebResponse response = (HttpWebResponse)Open(latestUrl, "text/html").GetResponse())
            {
                tag = ExtractTag(response.ResponseUri, repositoryPath);
            }
            if (string.IsNullOrEmpty(tag)) return null;

            string assetsUrl = "https://github.com" + repositoryPath.TrimEnd('/') +
                "/releases/expanded_assets/" + Uri.EscapeDataString(tag);
            string html;
            using (HttpWebResponse response = (HttpWebResponse)Open(assetsUrl, "text/html").GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                html = reader.ReadToEnd();
            }

            string version = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? tag.Substring(1)
                : tag;
            string fileName = assetNamePrefix + version + ".exe";
            ReleaseAssetCandidate asset = ParseAsset(html, tag, fileName, repositoryPath);
            if (asset == null) return null;
            return new ReleaseInfo(tag, null, new ReleaseAssetCandidate[] { asset });
        }

        private HttpWebRequest Open(string url, string accept)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.UserAgent = "WindowResizer/" + currentVersion;
            request.Accept = accept;
            request.AllowAutoRedirect = true;
            return request;
        }

        internal static string ExtractTag(Uri responseUri, string repositoryPath)
        {
            if (responseUri == null || string.IsNullOrEmpty(repositoryPath)) return null;
            if (responseUri.Scheme != "https" ||
                !string.Equals(responseUri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            string marker = repositoryPath.TrimEnd('/') + "/releases/tag/";
            string path = responseUri.AbsolutePath;
            if (!path.StartsWith(marker, StringComparison.OrdinalIgnoreCase)) return null;
            string tag = Uri.UnescapeDataString(path.Substring(marker.Length).Trim('/'));
            return SafeTag.IsMatch(tag) ? tag : null;
        }

        internal static ReleaseAssetCandidate ParseAsset(string html, string tag,
            string fileName, string repositoryPath)
        {
            if (string.IsNullOrEmpty(html) || string.IsNullOrEmpty(tag) ||
                string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(repositoryPath))
            {
                return null;
            }

            string expectedPath = repositoryPath.TrimEnd('/') +
                "/releases/download/" + tag + "/" + fileName;
            int assetIndex = html.IndexOf(expectedPath, StringComparison.OrdinalIgnoreCase);
            if (assetIndex < 0) return null;

            int blockEnd = html.IndexOf("</li>", assetIndex, StringComparison.OrdinalIgnoreCase);
            string block = blockEnd > assetIndex
                ? html.Substring(assetIndex, blockEnd - assetIndex)
                : html.Substring(assetIndex);
            Match digest = Sha256Digest.Match(block);
            if (!digest.Success) return null;

            return new ReleaseAssetCandidate(fileName,
                "https://github.com" + expectedPath,
                "sha256:" + digest.Groups[1].Value.ToLowerInvariant());
        }
    }
}
