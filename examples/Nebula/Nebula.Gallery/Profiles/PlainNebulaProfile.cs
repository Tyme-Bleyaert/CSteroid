using CSteroid.Nebula;

namespace Nebula.Gallery.Profiles
{
    internal sealed partial class PlainNebulaProfile : INebulaProfile
    {
        public NebulaFramework Framework => NebulaFramework.Plain;

        public string StylesheetPath => "_content/CSteroid.Nebula/css/nebula.plain.css";

        public string ResolveClass(in NebulaClassKey key, string? customClass)
        {
            return GalleryClassMerger.Merge(ResolveBaseClass(in key), customClass);
        }
    }
}
