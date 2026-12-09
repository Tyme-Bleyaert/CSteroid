using CSteroid.Nebula;

namespace Nebula.RenderBenchmarks
{
    public enum NavigationRendererKind
    {
        Empty,
        TailwindComponent,
        TailwindInline,
        TailwindHelper,
        TailwindStatic,
        MudBlazor
    }

    public sealed class NavigationBenchmarkRow
    {
        internal NavigationBenchmarkRow(
            string? href,
            string? text,
            NebulaVariant variant,
            NebulaSize size,
            string? customClass,
            string tailwindClasses,
            string tailwindMarkup)
        {
            Href = href;
            Text = text;
            Variant = variant;
            Size = size;
            CustomClass = customClass;
            TailwindClasses = tailwindClasses;
            TailwindMarkup = tailwindMarkup;
        }

        internal string? Href { get; }

        internal string? Text { get; }

        internal NebulaVariant Variant { get; }

        internal NebulaSize Size { get; }

        internal string? CustomClass { get; }

        internal string? TailwindClasses { get; }

        internal string TailwindMarkup { get; }
    }

    internal static class NavigationBenchmarkData
    {
        internal static NavigationBenchmarkRow[] Create(
            int itemCount,
            INebulaProfile profile,
            bool encodeContent = false)
        {
            var rows = new NavigationBenchmarkRow[itemCount];
            for (var index = 0; index < itemCount; index++)
            {
                var href = encodeContent
                    ? $"/items/{index}?q=rock'n'roll&next=%2Fitems%2F{index}"
                    : $"/items/{index}";
                var text = encodeContent
                    ? $"Item {index} <ready> & \"quoted\" 'single'"
                    : $"Item {index}";
                var variant = index % 7 == 0 ? NebulaVariant.Danger : NebulaVariant.Primary;
                var size = index % 5 == 0 ? NebulaSize.Large : NebulaSize.Default;
                var customClass = index % 3 == 0 ? "shadow-sm" : null;
                rows[index] = CreateRow(profile, href, text, variant, size, customClass);
            }

            return rows;
        }

        internal static NavigationBenchmarkRow CreateRow(
            INebulaProfile profile,
            string? href,
            string? text,
            NebulaVariant variant = NebulaVariant.None,
            NebulaSize size = NebulaSize.Default,
            string? customClass = null)
        {
            var key = new NebulaClassKey(
                NebulaComponent.NavigationLink,
                NebulaPart.Root,
                variant,
                size,
                NebulaState.None);
            var classes = profile.ResolveClass(in key, customClass);
            return new NavigationBenchmarkRow(
                href,
                text,
                variant,
                size,
                customClass,
                classes,
                NebulaRenderers.CreateStaticNavigationLinkMarkup(
                    profile,
                    href,
                    text,
                    variant,
                    size,
                    customClass));
        }
    }
}
