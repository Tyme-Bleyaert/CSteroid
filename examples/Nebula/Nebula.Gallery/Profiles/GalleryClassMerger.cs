namespace Nebula.Gallery.Profiles
{
    internal static class GalleryClassMerger
    {
        internal static string Merge(string classes, string? customClass)
        {
            return string.IsNullOrWhiteSpace(customClass)
                ? classes
                : classes + " " + customClass.Trim();
        }
    }
}
