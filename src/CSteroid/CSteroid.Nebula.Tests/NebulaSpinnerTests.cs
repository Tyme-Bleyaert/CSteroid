using Bunit;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaSpinnerTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-spinner nebula-spinner--danger nebula-spinner--large is-busy orders-loading")]
        [InlineData(NebulaFramework.Bootstrap, "spinner-border text-danger nebula-spinner--large orders-loading")]
        [InlineData(NebulaFramework.Tailwind, "inline-block animate-spin rounded-full border-current border-r-transparent align-middle text-red-600 h-12 w-12 border-4 orders-loading")]
        [InlineData(NebulaFramework.Bulma, "loader has-text-danger nebula-spinner--large orders-loading")]
        public void Spinner_renders_accessible_semantics_for_every_adapter(
            NebulaFramework framework,
            string expectedClasses)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaSpinner>(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Danger)
                .Add(component => component.Size, NebulaSize.Large)
                .Add(component => component.Label, "Loading orders")
                .Add(component => component.Class, "orders-loading")
                .Add(component => component.Style, "vertical-align: top"));

            var spinner = cut.Find("span[role='status']");
            Assert.Equal("Loading orders", spinner.GetAttribute("aria-label"));
            Assert.Equal(expectedClasses, spinner.GetAttribute("class"));
            Assert.Equal("vertical-align: top", spinner.GetAttribute("style"));
            Assert.Equal("spinner", spinner.GetAttribute("data-nebula-component"));
            Assert.Equal("root", spinner.GetAttribute("data-nebula-part"));
            Assert.Equal("busy", spinner.GetAttribute("data-nebula-state"));
        }

        [Fact]
        public void Parameter_changes_update_variant_size_and_accessible_name()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var cut = Render<NebulaSpinner>();
            var renderCount = cut.RenderCount;

            cut.Render(parameters => { });

            Assert.Equal(renderCount, cut.RenderCount);

            cut.Render(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Primary)
                .Add(component => component.Size, NebulaSize.Small)
                .Add(component => component.Label, "Loading profile"));

            var spinner = cut.Find("[role='status']");
            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal("Loading profile", spinner.GetAttribute("aria-label"));
            Assert.Equal(
                "nebula-spinner nebula-spinner--primary nebula-spinner--small is-busy",
                spinner.GetAttribute("class"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Blank_accessible_labels_are_rejected(string label)
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var exception = Assert.Throws<InvalidOperationException>(() =>
                Render<NebulaSpinner>(parameters => parameters
                    .Add(component => component.Label, label)));

            Assert.Contains("requires an accessible Label", exception.Message);
        }
    }
}
