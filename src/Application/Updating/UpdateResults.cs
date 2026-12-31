using WindowResizer.Domain;

namespace WindowResizer.Application.Updating
{
    internal enum UpdateCheckStatus
    {
        UpToDate,
        UpdateAvailable,
        Unreadable,
        NoPackage
    }

    internal sealed class UpdateCheckResult
    {
        public readonly UpdateCheckStatus Status;
        public readonly string Tag;
        public readonly string Notes;
        public readonly ReleasePackage Package;

        internal UpdateCheckResult(UpdateCheckStatus status, string tag, string notes,
            ReleasePackage package)
        {
            Status = status;
            Tag = tag;
            Notes = notes;
            Package = package;
        }
    }

    internal sealed class UpdateDownloadResult
    {
        public readonly bool Success;
        public readonly string InstallerPath;
        public readonly string ErrorMessage;

        internal UpdateDownloadResult(bool success, string installerPath, string errorMessage)
        {
            Success = success;
            InstallerPath = installerPath;
            ErrorMessage = errorMessage;
        }
    }
}
