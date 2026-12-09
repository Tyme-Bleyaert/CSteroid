using CSteroid.Nebula;

namespace Nebula.Gallery.Profiles
{
    internal sealed partial class Bootstrap5NebulaProfile : INebulaProfile
    {
        public NebulaFramework Framework => NebulaFramework.Bootstrap;

        public string StylesheetPath => "_content/CSteroid.Nebula/css/nebula.bootstrap5.css";

        public string ResolveClass(in NebulaClassKey key, string? customClass)
        {
            return GalleryClassMerger.Merge(ResolveBaseClass(in key), customClass);
        }
    }
}
