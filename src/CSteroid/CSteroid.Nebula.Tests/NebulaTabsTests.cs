using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaTabsTests : BunitContext
    {
        private const string ModulePath = "./_content/CSteroid.Nebula/NebulaTabs.razor.js";

        public NebulaTabsTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-tabs", "nebula-tabs__list", "is-selected", "nebula-tabs__panel")]
        [InlineData(NebulaFramework.Bootstrap, "nebula-tabs", "nav nav-tabs", "active", "p-3")]
        [InlineData(NebulaFramework.Tailwind, "w-full", "flex flex-wrap", "border-blue-600", "p-4")]
        [InlineData(NebulaFramework.Bulma, "nebula-tabs", "tabs nebula-tabs__list", "is-active", "nebula-tabs__panel")]
        public void Tabs_render_shared_semantics_and_adapter_classes(
            NebulaFramework framework,
            string expectedRootClass,
            string expectedListClass,
            string expectedSelectedClass,
            string expectedPanelClass)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaTabs>(parameters => parameters
                .Add(component => component.Label, "Account sections")
                .Add(component => component.Items, new[] { Tab("Profile"), Tab("Security") })
                .Add(component => component.SelectedIndex, 1)
                .Add(component => component.Class, "account-tabs")
                .Add(component => component.ListClass, "account-tabs__list")
                .Add(component => component.TabClass, "account-tabs__tab")
                .Add(component => component.PanelClass, "account-tabs__panel")
                .Add(component => component.Style, "--account-tabs-scope: 1"));

            var root = cut.Find("[data-nebula-component='tabs'][data-nebula-part='root']");
            var list = cut.Find("[role='tablist']");
            var tabs = cut.FindAll("[role='tab']");
            var panels = cut.FindAll("[role='tabpanel']");
            Assert.Contains(expectedRootClass, root.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("account-tabs", root.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Equal("--account-tabs-scope: 1", root.GetAttribute("style"));
            Assert.Contains(expectedListClass, list.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("account-tabs__list", list.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains(expectedSelectedClass, tabs[1].GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("account-tabs__tab", tabs[1].GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains(expectedPanelClass, panels[1].GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("account-tabs__panel", panels[1].GetAttribute("class"), StringComparison.Ordinal);
            Assert.Equal("true", tabs[1].GetAttribute("aria-selected"));
            Assert.Equal("0", tabs[1].GetAttribute("tabindex"));
            Assert.Equal("-1", tabs[0].GetAttribute("tabindex"));
            Assert.Equal(tabs[1].Id, panels[1].GetAttribute("aria-labelledby"));
            Assert.Equal(panels[1].Id, tabs[1].GetAttribute("aria-controls"));
            Assert.True(panels[0].HasAttribute("hidden"));
            Assert.False(panels[1].HasAttribute("hidden"));
        }

        [Fact]
        public async Task Cached_callbacks_use_current_items_after_same_count_updates()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var selections = new List<int>();
            var callback = EventCallback.Factory.Create<int>(this, selections.Add);
            var cut = Render<NebulaTabs>(parameters => parameters
                .Add(component => component.Label, "Account sections")
                .Add(component => component.Items, new[] { Tab("Profile"), Tab("Security") })
                .Add(component => component.SelectedIndex, 0)
                .Add(component => component.SelectedIndexChanged, callback));
            var originalSecondTabId = cut.FindAll("[role='tab']")[1].Id;

            cut.Render(parameters => parameters
                .Add(component => component.Label, "Account sections")
                .Add(component => component.Items, new[] { Tab("Details"), Tab("Credentials") })
                .Add(component => component.SelectedIndex, 0)
                .Add(component => component.SelectedIndexChanged, callback));

            var tabs = cut.FindAll("[role='tab']");
            Assert.Equal(originalSecondTabId, tabs[1].Id);
            await tabs[1].ClickAsync(new MouseEventArgs());

            Assert.Equal(new[] { 1 }, selections);
            tabs = cut.FindAll("[role='tab']");
            Assert.Equal("false", tabs[0].GetAttribute("aria-selected"));
            Assert.Equal("true", tabs[1].GetAttribute("aria-selected"));
            Assert.Equal("Credentials", tabs[1].TextContent.Trim());
        }

        [Fact]
        public async Task Keyboard_navigation_skips_disabled_tabs_and_preserves_tab_navigation()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var selections = new List<int>();
            var cut = Render<NebulaTabs>(parameters => parameters
                .Add(component => component.Label, "Account sections")
                .Add(
                    component => component.Items,
                    new[] { Tab("Profile"), Tab("Security", disabled: true), Tab("Billing") })
                .Add(component => component.SelectedIndex, 0)
                .Add(
                    component => component.SelectedIndexChanged,
                    EventCallback.Factory.Create<int>(this, selections.Add)));
            var list = cut.Find("[role='tablist']");

            await list.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal(new[] { 2 }, selections);
            Assert.Equal("true", cut.FindAll("[role='tab']")[2].GetAttribute("aria-selected"));

            await list.KeyDownAsync(new KeyboardEventArgs { Key = "Home" });
            Assert.Equal(new[] { 2, 0 }, selections);

            await list.KeyDownAsync(new KeyboardEventArgs { Key = "End" });
            Assert.Equal(new[] { 2, 0, 2 }, selections);

            await list.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowLeft" });
            Assert.Equal(new[] { 2, 0, 2, 0 }, selections);
            Assert.Equal("true", cut.FindAll("[role='tab']")[0].GetAttribute("aria-selected"));

            await list.KeyDownAsync(new KeyboardEventArgs { Key = "Tab" });
            Assert.Equal(new[] { 2, 0, 2, 0 }, selections);
        }

        [Fact]
        public async Task Disabled_tabs_ignore_clicks()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var selections = new List<int>();
            var cut = Render<NebulaTabs>(parameters => parameters
                .Add(component => component.Label, "Account sections")
                .Add(component => component.Items, new[] { Tab("Profile"), Tab("Security", disabled: true) })
                .Add(component => component.SelectedIndex, 0)
                .Add(
                    component => component.SelectedIndexChanged,
                    EventCallback.Factory.Create<int>(this, selections.Add)));

            await cut.FindAll("[role='tab']")[1].ClickAsync(new MouseEventArgs());

            Assert.Empty(selections);
            Assert.Equal("true", cut.FindAll("[role='tab']")[0].GetAttribute("aria-selected"));
        }

        [Theory]
        [InlineData(-1, 0)]
        [InlineData(2, 0)]
        [InlineData(1, 1)]
        public void Invalid_selection_is_rejected(int selectedIndex, int disabledIndex)
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var items = new[] { Tab("Profile"), Tab("Security", disabled: disabledIndex == 1) };

            Assert.Throws<InvalidOperationException>(() => Render<NebulaTabs>(parameters => parameters
                .Add(component => component.Label, "Account sections")
                .Add(component => component.Items, items)
                .Add(component => component.SelectedIndex, selectedIndex)));
        }

        [Fact]
        public void An_accessible_label_is_required()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            Assert.Throws<InvalidOperationException>(() => Render<NebulaTabs>());
        }

        [Fact]
        public async Task Disposal_detaches_keyboard_listeners_once()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var module = JSInterop.SetupModule(ModulePath);
            var cut = Render<NebulaTabs>(parameters => parameters
                .Add(component => component.Label, "Account sections")
                .Add(component => component.Items, new[] { Tab("Profile") }));

            await cut.Instance.DisposeAsync();
            await cut.Instance.DisposeAsync();

            Assert.Single(module.Invocations, invocation => invocation.Identifier == "attach");
            Assert.Single(module.Invocations, invocation => invocation.Identifier == "detach");
        }

        private static NebulaTabItem Tab(string title, bool disabled = false)
        {
            return new NebulaTabItem(title, builder => builder.AddContent(0, title + " panel"))
            {
                Disabled = disabled
            };
        }
    }
}
