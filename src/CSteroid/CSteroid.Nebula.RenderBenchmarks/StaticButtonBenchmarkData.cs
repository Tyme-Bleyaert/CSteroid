using CSteroid.Nebula;

namespace Nebula.RenderBenchmarks
{
    public enum StaticButtonRendererKind
    {
        Empty,
        NebulaText,
        Inline,
        Helper,
        Static
    }

    public sealed class StaticButtonBenchmarkRow
    {
        internal StaticButtonBenchmarkRow(
            NebulaVariant variant,
            NebulaSize size,
            string classes,
            string text,
            string markup)
        {
            Variant = variant;
            Size = size;
            Classes = classes;
            Text = text;
            Markup = markup;
        }

        internal NebulaVariant Variant { get; }

        internal NebulaSize Size { get; }

        internal string Classes { get; }

        internal string Text { get; }

        internal string Markup { get; }
    }

    internal static class StaticButtonBenchmarkData
    {
        internal static StaticButtonBenchmarkRow[] Create(
            INebulaProfile profile,
            int itemCount,
            bool encodeContent = false)
        {
            var rows = new StaticButtonBenchmarkRow[itemCount];
            for (var index = 0; index < itemCount; index++)
            {
                var variant = index % 7 == 0 ? NebulaVariant.Danger : NebulaVariant.Primary;
                var size = index % 5 == 0 ? NebulaSize.Large : NebulaSize.Default;
                var key = new NebulaClassKey(
                    NebulaComponent.Button,
                    NebulaPart.Root,
                    variant,
                    size,
                    NebulaState.None);
                var classes = profile.ResolveClass(in key, "benchmark-item");
                var text = encodeContent
                    ? $"Item {index} <ready> & \"quoted\""
                    : $"Item {index}";
                var markup = InlineButtonRenderer.CreateStaticMarkup(classes, text);
                rows[index] = new StaticButtonBenchmarkRow(variant, size, classes, text, markup);
            }

            return rows;
        }
    }
}
