using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaAlertTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-alert nebula-alert--success account-alert")]
        [InlineData(NebulaFramework.Bootstrap, "alert alert-success account-alert")]
        [InlineData(NebulaFramework.Tailwind, "rounded-lg border px-4 py-3 text-sm border-green-200 bg-green-50 text-green-800 account-alert")]
        [InlineData(NebulaFramework.Bulma, "notification is-success account-alert")]
        public void Alert_renders_the_same_semantics_for_every_adapter(
            NebulaFramework framework,
            string expectedClasses)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaAlert>(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Success)
                .Add(component => component.Text, "Changes saved")
                .Add(component => component.Class, "account-alert")
                .Add(component => component.Style, "--nebula-alert-radius: 13px"));

            var alert = cut.Find("[role='alert']");
            Assert.Equal("Changes saved", alert.TextContent.Trim());
            Assert.Equal(expectedClasses, alert.GetAttribute("class"));
            Assert.Equal("--nebula-alert-radius: 13px", alert.GetAttribute("style"));
            Assert.Equal("alert", alert.GetAttribute("data-nebula-component"));
            Assert.Equal("root", alert.GetAttribute("data-nebula-part"));
            Assert.Equal("none", alert.GetAttribute("data-nebula-state"));
        }

        [Fact]
        public void Child_content_takes_precedence_over_text()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaAlert>(parameters => parameters
                .Add(component => component.Text, "Ignored")
                .Add(component => component.ChildContent, builder =>
                {
                    builder.OpenElement(0, "strong");
                    builder.AddContent(1, "Changes saved");
                    builder.CloseElement();
                }));

            Assert.Equal("Changes saved", cut.Find("strong").TextContent);
            Assert.DoesNotContain("Ignored", cut.Markup, StringComparison.Ordinal);
        }

        [Fact]
        public void Unchanged_inputs_skip_rendering_and_changes_update_the_alert()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var cut = Render<NebulaAlert>(parameters => parameters
                .Add(component => component.Text, "Changes saved"));
            var renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Text, "Changes saved"));

            Assert.Equal(renderCount, cut.RenderCount);

            cut.Render(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Danger)
                .Add(component => component.Text, "Save failed"));

            var alert = cut.Find("[role='alert']");
            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal("Save failed", alert.TextContent.Trim());
            Assert.Equal("nebula-alert nebula-alert--danger", alert.GetAttribute("class"));
        }
    }
}
