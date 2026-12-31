using static CSteroid.Nebula.Generator.Tests.NebulaTestExecution;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaRendererTests
    {
        [Theory]
        [InlineData("Plain", "", "UsePlain")]
        [InlineData("Bootstrap", "5", "UseBootstrap")]
        [InlineData("Tailwind", "4", "UseTailwind")]
        [InlineData("Bulma", "1", "UseBulma")]
        public async Task Component_inline_and_static_renderers_have_identical_dom(
            string framework,
            string version,
            string registration)
        {
            var output = RunGenerator(
                HostProperties(framework, version),
                out var diagnostics,
                SelectionEvidence(framework, version),
                ProbeSource(registration));
            Assert.Empty(diagnostics);
            var assembly = EmitAndLoad(output);

            var html = await (Task<string[]>)Invoke(assembly, "Render")!;

            for (var scenario = 0; scenario < 2; scenario++)
            {
                var start = scenario * 6;
                Assert.Equal(html[start], html[start + 1]);
                Assert.Equal(html[start], html[start + 2]);
                Assert.Equal(html[start + 3], html[start + 4]);
                Assert.Equal(html[start + 3], html[start + 5]);
            }

            Assert.Contains(
                "href=\"/items/0?q=rock&#x27;n&#x27;roll&amp;next=%2Fitems%2F0\"",
                html[0],
                StringComparison.Ordinal);
            Assert.Contains(
                "Item &lt;ready&gt; &amp; &quot;quoted&quot; &#x27;single&#x27;",
                html[0],
                StringComparison.Ordinal);
            Assert.Contains("Item &lt;ready&gt;", html[3], StringComparison.Ordinal);
            Assert.DoesNotContain("href=", html[6], StringComparison.Ordinal);
            Assert.DoesNotContain("style=", html[6], StringComparison.Ordinal);
            Assert.All(html, value => Assert.DoesNotContain("onclick", value, StringComparison.OrdinalIgnoreCase));
        }

        private static string ProbeSource(string registration) => $$"""
            using System;
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using CSteroid.Nebula;
            using Microsoft.AspNetCore.Components;
            using Microsoft.AspNetCore.Components.Rendering;
            using Microsoft.AspNetCore.Components.Web;
            using Microsoft.Extensions.DependencyInjection;
            using Microsoft.Extensions.Logging.Abstractions;

            public static class Host
            {
                public static async Task<string[]> Render()
                {
                    var services = new ServiceCollection();
                    services.AddNebula(options => options.Css.{{registration}}());
                    using var provider = services.BuildServiceProvider();
                    await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);
                    var html = new string[12];
                    for (var scenario = 0; scenario < 2; scenario++)
                    {
                        for (var mode = 0; mode < 6; mode++)
                        {
                            var index = scenario * 6 + mode;
                            html[index] = await renderer.Dispatcher.InvokeAsync(async () =>
                            {
                                var content = await renderer.RenderComponentAsync<Probe>(
                                    ParameterView.FromDictionary(new Dictionary<string, object?>
                                    {
                                        [nameof(Probe.Mode)] = mode,
                                        [nameof(Probe.UseNulls)] = scenario == 1
                                    }));
                                return content.ToHtmlString();
                            });
                        }
                    }

                    return html;
                }
            }

            public sealed class Probe : ComponentBase
            {
                private const string Href = "/items/0?q=rock'n'roll&next=%2Fitems%2F0";
                private const string Text = "Item <ready> & \"quoted\" 'single'";
                private string? _navigationMarkup;
                private string? _badgeMarkup;

                [Inject]
                public INebulaProfile Profile { get; set; } = default!;

                [Parameter]
                public int Mode { get; set; }

                [Parameter]
                public bool UseNulls { get; set; }

                private string? HrefValue => UseNulls ? null : Href;

                private string? TextValue => UseNulls ? null : Text;

                private string? ClassValue => UseNulls ? null : "custom";

                private string? StyleValue => UseNulls ? null : "color: red";

                private NebulaVariant VariantValue => UseNulls ? NebulaVariant.None : NebulaVariant.Primary;

                private NebulaSize SizeValue => UseNulls ? NebulaSize.Default : NebulaSize.Large;

                protected override void OnInitialized()
                {
                    _navigationMarkup = NebulaRenderers.CreateStaticNavigationLinkMarkup(
                        Profile, HrefValue, TextValue, VariantValue, SizeValue, ClassValue, StyleValue);
                    _badgeMarkup = NebulaRenderers.CreateStaticBadgeMarkup(
                        Profile, TextValue, VariantValue, SizeValue, ClassValue, StyleValue);
                }

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    switch (Mode)
                    {
                        case 0:
                            builder.OpenComponent<NebulaNavigationLink>(0);
                            builder.AddAttribute(1, nameof(NebulaNavigationLink.Href), HrefValue);
                            builder.AddAttribute(2, nameof(NebulaNavigationLink.Text), TextValue);
                            builder.AddAttribute(3, nameof(NebulaNavigationLink.Variant), VariantValue);
                            builder.AddAttribute(4, nameof(NebulaNavigationLink.Size), SizeValue);
                            builder.AddAttribute(5, nameof(NebulaNavigationLink.Class), ClassValue);
                            builder.AddAttribute(6, nameof(NebulaNavigationLink.Style), StyleValue);
                            builder.CloseComponent();
                            break;
                        case 1:
                            NebulaRenderers.RenderNavigationLink(
                                builder, 0, Profile, HrefValue, TextValue, VariantValue, SizeValue, ClassValue, StyleValue);
                            break;
                        case 2:
                            NebulaRenderers.RenderStaticNavigationLink(builder, 0, _navigationMarkup!);
                            break;
                        case 3:
                            builder.OpenComponent<NebulaBadge>(0);
                            builder.AddAttribute(1, nameof(NebulaBadge.Text), TextValue);
                            builder.AddAttribute(2, nameof(NebulaBadge.Variant), VariantValue);
                            builder.AddAttribute(3, nameof(NebulaBadge.Size), SizeValue);
                            builder.AddAttribute(4, nameof(NebulaBadge.Class), ClassValue);
                            builder.AddAttribute(5, nameof(NebulaBadge.Style), StyleValue);
                            builder.CloseComponent();
                            break;
                        case 4:
                            NebulaRenderers.RenderBadge(
                                builder, 0, Profile, TextValue, VariantValue, SizeValue, ClassValue, StyleValue);
                            break;
                        case 5:
                            NebulaRenderers.RenderStaticBadge(builder, 0, _badgeMarkup!);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(nameof(Mode));
                    }
                }
            }
            """;
    }
}
