using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaTooltipTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-tooltip", "nebula-tooltip__content")]
        [InlineData(NebulaFramework.Bootstrap, "d-inline-flex", "nebula-tooltip__content")]
        [InlineData(NebulaFramework.Tailwind, "relative inline-flex", "bg-gray-950")]
        [InlineData(NebulaFramework.Bulma, "is-inline-flex", "nebula-tooltip__content")]
        public void Tooltip_renders_a_described_focusable_trigger_for_every_adapter(
            NebulaFramework framework,
            string expectedRootClass,
            string expectedContentClass)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaTooltip>(parameters => parameters
                .Add(component => component.Text, "Saved nightly")
                .Add(component => component.ChildContent, builder => builder.AddContent(0, "Storage policy"))
                .Add(component => component.Class, "storage-tooltip")
                .Add(component => component.TriggerClass, "storage-tooltip__trigger")
                .Add(component => component.ContentClass, "storage-tooltip__content"));

            var root = cut.Find("[data-nebula-component='tooltip'][data-nebula-part='root']");
            var trigger = cut.Find("[data-nebula-part='trigger']");
            var tooltip = cut.Find("[role='tooltip']");
            Assert.Contains(expectedRootClass, root.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("storage-tooltip", root.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Equal("0", root.GetAttribute("tabindex"));
            Assert.Equal(tooltip.Id, root.GetAttribute("aria-describedby"));
            Assert.Equal("Storage policy", trigger.TextContent.Trim());
            Assert.Contains("storage-tooltip__trigger", trigger.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Equal("Saved nightly", tooltip.TextContent.Trim());
            Assert.Contains(expectedContentClass, tooltip.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("storage-tooltip__content", tooltip.GetAttribute("class"), StringComparison.Ordinal);
        }

        [Fact]
        public void Unchanged_inputs_skip_rendering_and_changes_update_the_tooltip()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            RenderFragment childContent = builder => builder.AddContent(0, "Save");
            var cut = Render<NebulaTooltip>(parameters => parameters
                .Add(component => component.Text, "Save changes")
                .Add(component => component.ChildContent, childContent)
                .Add(component => component.Class, "save-tooltip")
                .Add(component => component.TriggerClass, "save-tooltip__trigger")
                .Add(component => component.ContentClass, "save-tooltip__content"));
            var renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Text, "Save changes")
                .Add(component => component.ChildContent, childContent)
                .Add(component => component.Class, "save-tooltip")
                .Add(component => component.TriggerClass, "save-tooltip__trigger")
                .Add(component => component.ContentClass, "save-tooltip__content"));

            Assert.Equal(renderCount, cut.RenderCount);

            cut.Render(parameters => parameters
                .Add(component => component.Text, "Store changes")
                .Add(component => component.ChildContent, childContent)
                .Add(component => component.Class, "save-tooltip")
                .Add(component => component.TriggerClass, "save-tooltip__trigger")
                .Add(component => component.ContentClass, "save-tooltip__content")
                .Add(component => component.Style, "--nebula-tooltip-z-index: 1200"));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal("Store changes", cut.Find("[role='tooltip']").TextContent.Trim());
            Assert.Equal(
                "--nebula-tooltip-z-index: 1200",
                cut.Find("[data-nebula-part='root']").GetAttribute("style"));
        }

        [Fact]
        public void Changed_child_content_still_renders()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var cut = Render<NebulaTooltip>(parameters => parameters
                .Add(component => component.Text, "Save changes")
                .Add(component => component.ChildContent, builder => builder.AddContent(0, "Save")));
            var renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Text, "Save changes")
                .Add(component => component.ChildContent, builder => builder.AddContent(0, "Store")));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal("Store", cut.Find("[data-nebula-part='trigger']").TextContent.Trim());
        }

        [Fact]
        public void Tooltip_text_is_required()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            Assert.Throws<InvalidOperationException>(() => Render<NebulaTooltip>());
        }
    }
}
