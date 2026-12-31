using System.Collections.Generic;
using WindowResizer.Domain;

namespace WindowResizer.Application.Updating
{
    internal sealed class ReleaseInfo
    {
        public readonly string Tag;
        public readonly string Notes;
        public readonly IList<ReleaseAssetCandidate> Assets;

        public ReleaseInfo(string tag, string notes, IList<ReleaseAssetCandidate> assets)
        {
            Tag = tag;
            Notes = notes;
            Assets = assets;
        }
    }
}
