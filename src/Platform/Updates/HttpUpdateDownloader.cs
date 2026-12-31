using System;
using System.IO;
using System.Net;
using WindowResizer.Application.Ports;

namespace WindowResizer.Platform.Updates
{
    internal sealed class HttpUpdateDownloader : IUpdateDownloader
    {
        private readonly string currentVersion;

        public HttpUpdateDownloader(string currentVersion)
        {
            this.currentVersion = currentVersion;
        }

        public string Download(string downloadUrl, string fileName, Action<long, long> onProgress)
        {
            string tempDir = Path.Combine(Path.GetTempPath(),
                "WindowResizer-Update-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string destPath = Path.Combine(tempDir, fileName);

            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(downloadUrl);
            request.Method = "GET";
            request.Timeout = 20000;
            request.ReadWriteTimeout = 30000;
            request.UserAgent = "WindowResizer/" + currentVersion;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream input = response.GetResponseStream())
            using (FileStream output = new FileStream(destPath, FileMode.Create, FileAccess.Write))
            {
                long total = response.ContentLength;
                byte[] buffer = new byte[64 * 1024];
                long received = 0;
                int read;
                int lastNotifyMs = 0;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    received += read;
                    int now = Environment.TickCount;
                    if (now - lastNotifyMs >= 120)
                    {
                        lastNotifyMs = now;
                        if (onProgress != null) onProgress(received, total);
                    }
                }
                if (onProgress != null) onProgress(received, total);
            }
            return destPath;
        }
    }
}
