using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaDeclaredComponentTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain)]
        [InlineData(NebulaFramework.Bootstrap)]
        [InlineData(NebulaFramework.Tailwind)]
        [InlineData(NebulaFramework.Bulma)]
        public void Navigation_link_renders_declared_parameters(NebulaFramework framework)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaNavigationLink>(parameters => parameters
                .Add(component => component.Href, "/items?q=rock&roll")
                .Add(component => component.Text, "Open <item>")
                .Add(component => component.Variant, NebulaVariant.Primary)
                .Add(component => component.Size, NebulaSize.Large)
                .Add(component => component.Class, "custom-link")
                .Add(component => component.Style, "color: red"));

            var link = cut.Find("a");
            Assert.Equal("/items?q=rock&roll", link.GetAttribute("href"));
            Assert.Equal("Open <item>", link.TextContent);
            Assert.Equal("navigation-link", link.GetAttribute("data-nebula-component"));
            Assert.Equal("root", link.GetAttribute("data-nebula-part"));
            Assert.Equal("none", link.GetAttribute("data-nebula-state"));
            Assert.Equal("color: red", link.GetAttribute("style"));
            Assert.Contains("custom-link", link.GetAttribute("class"), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(NebulaFramework.Plain)]
        [InlineData(NebulaFramework.Bootstrap)]
        [InlineData(NebulaFramework.Tailwind)]
        [InlineData(NebulaFramework.Bulma)]
        public void Badge_renders_declared_parameters(NebulaFramework framework)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaBadge>(parameters => parameters
                .Add(component => component.Text, "New")
                .Add(component => component.Variant, NebulaVariant.Success)
                .Add(component => component.Size, NebulaSize.Small)
                .Add(component => component.Class, "custom-badge"));

            var badge = cut.Find("span");
            Assert.Equal("New", badge.TextContent);
            Assert.Equal("badge", badge.GetAttribute("data-nebula-component"));
            Assert.Equal("root", badge.GetAttribute("data-nebula-part"));
            Assert.Equal("none", badge.GetAttribute("data-nebula-state"));
            Assert.Contains("custom-badge", badge.GetAttribute("class"), StringComparison.Ordinal);
        }

        [Fact]
        public void Generated_components_splat_additional_attributes_before_owned_attributes()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaBadge>(parameters => parameters
                .Add(component => component.Text, "New")
                .Add(component => component.Class, "custom-badge")
                .Add(component => component.Style, "color: red")
                .Add(component => component.AdditionalAttributes, new Dictionary<string, object>
                {
                    ["data-testid"] = "new-badge",
                    ["title"] = "New item",
                    ["class"] = "consumer-class",
                    ["style"] = "color: blue",
                    ["data-nebula-component"] = "consumer"
                }));

            var badge = cut.Find("span");
            Assert.Equal("new-badge", badge.GetAttribute("data-testid"));
            Assert.Equal("New item", badge.GetAttribute("title"));
            Assert.Equal("nebula-badge custom-badge", badge.GetAttribute("class"));
            Assert.Equal("color: red", badge.GetAttribute("style"));
            Assert.Equal("badge", badge.GetAttribute("data-nebula-component"));
        }

        [Fact]
        public async Task Null_navigation_values_omit_optional_attributes_and_content()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            await using var renderer = new HtmlRenderer(Services, NullLoggerFactory.Instance);

            var html = await renderer.Dispatcher.InvokeAsync(async () =>
            {
                var content = await renderer.RenderComponentAsync<NebulaNavigationLink>();
                return content.ToHtmlString();
            });

            Assert.DoesNotContain("href=", html, StringComparison.Ordinal);
            Assert.DoesNotContain("style=", html, StringComparison.Ordinal);
            Assert.EndsWith("></a>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Badge_content_changes_reuse_the_cached_root_class()
        {
            var profile = new CountingProfile();
            Services.AddSingleton<INebulaProfile>(profile);
            var cut = Render<NebulaBadge>(parameters => parameters
                .Add(component => component.Text, "Before"));

            cut.Render(parameters => parameters
                .Add(component => component.Text, "After"));

            Assert.Equal("After", cut.Find("span").TextContent);
            Assert.Equal(1, profile.ResolveCount);
        }

        private sealed class CountingProfile : INebulaProfile
        {
            public int ResolveCount { get; private set; }

            public NebulaFramework Framework => NebulaFramework.Plain;

            public string StylesheetPath => "unused.css";

            public string ResolveClass(in NebulaClassKey key, string? customClass)
            {
                ResolveCount++;
                return "resolved";
            }
        }
    }
}
