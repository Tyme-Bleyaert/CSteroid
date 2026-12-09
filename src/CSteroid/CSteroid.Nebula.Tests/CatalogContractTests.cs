using System.Text.Json;
using CSteroid.Nebula;
using Microsoft.Extensions.DependencyInjection;

namespace CSteroid.Nebula.Tests
{
    public sealed class CatalogContractTests
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        [Theory]
        [InlineData(NebulaFramework.Plain, "plain")]
        [InlineData(NebulaFramework.Bootstrap, "bootstrap5")]
        [InlineData(NebulaFramework.Tailwind, "tailwind4")]
        [InlineData(NebulaFramework.Bulma, "bulma1")]
        public void Every_catalog_key_resolves_to_its_exact_adapter_classes(
            NebulaFramework framework,
            string adapterId)
        {
            var manifest = JsonSerializer.Deserialize<CatalogManifest>(
                File.ReadAllText("nebula.rows.json"),
                SerializerOptions);
            Assert.NotNull(manifest);
            Assert.Equal(271, manifest.Rows.Count);

            var services = new ServiceCollection();
            services.AddTestNebula(framework);
            using var provider = services.BuildServiceProvider();
            var profile = provider.GetRequiredService<INebulaProfile>();

            foreach (var row in manifest.Rows)
            {
                var key = new NebulaClassKey(
                    (NebulaComponent)row.Component,
                    (NebulaPart)row.Part,
                    (NebulaVariant)row.Variant,
                    (NebulaSize)row.Size,
                    (NebulaState)row.State);

                Assert.Equal(row.Classes[adapterId], profile.ResolveClass(in key, null));
            }
        }

        private sealed class CatalogManifest
        {
            public List<CatalogRow> Rows { get; set; } = new();
        }

        private sealed class CatalogRow
        {
            public int Component { get; set; }

            public int Part { get; set; }

            public int Variant { get; set; }

            public int Size { get; set; }

            public int State { get; set; }

            public Dictionary<string, string> Classes { get; set; } = new();
        }
    }
}
