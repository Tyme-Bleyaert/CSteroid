using CSteroid.Nebula;
using TailwindMerge;

namespace Nebula.Gallery.Profiles
{
    internal sealed partial class Tailwind4NebulaProfile : INebulaProfile
    {
        private readonly TwMerge _merger = new();

        public NebulaFramework Framework => NebulaFramework.Tailwind;

        public string StylesheetPath => "_content/CSteroid.Nebula/css/nebula.tailwind4.css";

        public string ResolveClass(in NebulaClassKey key, string? customClass)
        {
            var classes = ResolveBaseClass(in key);
            return string.IsNullOrWhiteSpace(customClass)
                ? classes
                : _merger.Merge(classes, customClass.Trim())!;
        }
    }
}
