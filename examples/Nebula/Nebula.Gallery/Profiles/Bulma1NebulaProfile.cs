using CSteroid.Nebula;

namespace Nebula.Gallery.Profiles
{
    internal sealed partial class Bulma1NebulaProfile : INebulaProfile
    {
        public NebulaFramework Framework => NebulaFramework.Bulma;

        public string StylesheetPath => "_content/CSteroid.Nebula/css/nebula.bulma1.css";

        public string ResolveClass(in NebulaClassKey key, string? customClass)
        {
            return GalleryClassMerger.Merge(ResolveBaseClass(in key), customClass);
        }
    }
}
