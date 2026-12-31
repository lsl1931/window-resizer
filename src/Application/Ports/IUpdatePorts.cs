using System;
using WindowResizer.Application.Updating;

namespace WindowResizer.Application.Ports
{
    internal interface IReleaseSource
    {
        ReleaseInfo FetchLatest();
    }

    internal interface IUpdateDownloader
    {
        string Download(string downloadUrl, string fileName, Action<long, long> onProgress);
    }

    internal interface IFileHasher
    {
        string ComputeSha256Hex(string filePath);
    }

    internal interface IUpdateInstaller
    {
        void StartInstall(string installerPath);
    }
}
