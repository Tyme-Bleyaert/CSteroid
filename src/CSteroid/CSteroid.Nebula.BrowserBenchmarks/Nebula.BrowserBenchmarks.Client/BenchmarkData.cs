using CSteroid.Nebula;

namespace Nebula.BrowserBenchmarks.Client
{
    public sealed record BenchmarkRow(
        NebulaVariant Variant,
        NebulaSize Size,
        string Classes,
        string Text,
        bool Disabled,
        string Markup);

    public static class BenchmarkData
    {
        public const int ItemCount = 1000;

        public static BenchmarkRow[] GetRows(INebulaProfile profile) => CreateRows(profile);

        public static BenchmarkRow WithText(INebulaProfile profile, BenchmarkRow row, string text) =>
            CreateRow(profile, row.Variant, row.Size, text, row.Disabled);

        public static BenchmarkRow ToggleDisabled(INebulaProfile profile, BenchmarkRow row) =>
            CreateRow(profile, row.Variant, row.Size, row.Text, !row.Disabled);

        private static BenchmarkRow[] CreateRows(INebulaProfile profile)
        {
            var rows = new BenchmarkRow[ItemCount];
            for (var index = 0; index < rows.Length; index++)
            {
                var variant = index % 7 == 0 ? NebulaVariant.Danger : NebulaVariant.Primary;
                var size = index % 5 == 0 ? NebulaSize.Large : NebulaSize.Default;
                rows[index] = CreateRow(profile, variant, size, $"Item {index}", false);
            }

            return rows;
        }

        private static BenchmarkRow CreateRow(
            INebulaProfile profile,
            NebulaVariant variant,
            NebulaSize size,
            string text,
            bool disabled)
        {
            var key = new NebulaClassKey(
                NebulaComponent.Button,
                NebulaPart.Root,
                variant,
                size,
                disabled ? NebulaState.Disabled : NebulaState.None);
            var classes = profile.ResolveClass(in key, "benchmark-item");
            return new BenchmarkRow(
                variant,
                size,
                classes,
                text,
                disabled,
                BenchmarkButtonRenderer.CreateStaticMarkup(classes, text, disabled));
        }
    }
}
