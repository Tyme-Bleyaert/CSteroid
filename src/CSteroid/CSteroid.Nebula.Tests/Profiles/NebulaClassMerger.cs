namespace CSteroid.Nebula.Tests.Profiles
{
    internal static class NebulaClassMerger
    {
        internal static string Merge(string classes, string? customClass)
        {
            if (string.IsNullOrWhiteSpace(customClass))
            {
                return classes;
            }

            return classes + " " + customClass.Trim();
        }
    }
}
