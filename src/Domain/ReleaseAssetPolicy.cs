using System;
using System.Collections.Generic;

namespace WindowResizer.Domain
{
    internal sealed class ReleaseAssetCandidate
    {
        public readonly string Name;
        public readonly string DownloadUrl;
        public readonly string Digest;

        public ReleaseAssetCandidate(string name, string downloadUrl, string digest)
        {
            Name = name;
            DownloadUrl = downloadUrl;
            Digest = digest;
        }
    }

    internal sealed class ReleasePackage
    {
        public readonly string FileName;
        public readonly string DownloadUrl;
        public readonly string Sha256Hex;

        public ReleasePackage(string fileName, string downloadUrl, string sha256Hex)
        {
            FileName = fileName;
            DownloadUrl = downloadUrl;
            Sha256Hex = sha256Hex;
        }
    }

    internal static class ReleaseAssetPolicy
    {
        public static ReleasePackage Select(string tag, IList<ReleaseAssetCandidate> assets,
            string repositoryPath, string assetNamePrefix)
        {
            if (string.IsNullOrEmpty(tag) || assets == null ||
                string.IsNullOrEmpty(repositoryPath) || string.IsNullOrEmpty(assetNamePrefix))
            {
                return null;
            }

            string safeTag = tag.Trim();
            string version = safeTag.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? safeTag.Substring(1)
                : safeTag;
            string expectedName = assetNamePrefix + version + ".exe";

            for (int i = 0; i < assets.Count; i++)
            {
                ReleaseAssetCandidate candidate = assets[i];
                if (candidate == null || !string.Equals(candidate.Name, expectedName, StringComparison.Ordinal))
                    continue;

                string sha256 = ParseSha256Hex(candidate.Digest);
                if (sha256 == null) return null;
                if (!IsTrustedDownloadUrl(candidate.DownloadUrl, repositoryPath)) return null;
                return new ReleasePackage(expectedName, candidate.DownloadUrl, sha256);
            }
            return null;
        }

        internal static string ParseSha256Hex(string digest)
        {
            if (string.IsNullOrEmpty(digest)) return null;
            if (!digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) return null;
            string hex = digest.Substring("sha256:".Length).ToLowerInvariant();
            if (hex.Length != 64) return null;
            for (int i = 0; i < hex.Length; i++)
            {
                char c = hex[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return null;
            }
            return hex;
        }

        internal static bool IsTrustedDownloadUrl(string url, string repositoryPath)
        {
            Uri uri;
            if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out uri) ||
                uri.Scheme != "https")
            {
                return false;
            }

            string host = uri.Host.ToLowerInvariant();
            bool trustedHost = host == "github.com" ||
                host.EndsWith(".githubusercontent.com", StringComparison.Ordinal);
            if (!trustedHost) return false;

            if (host == "github.com")
            {
                string releasesPath = repositoryPath.TrimEnd('/') + "/releases/";
                if (uri.AbsolutePath.IndexOf(releasesPath, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }
            return true;
        }
    }
}
