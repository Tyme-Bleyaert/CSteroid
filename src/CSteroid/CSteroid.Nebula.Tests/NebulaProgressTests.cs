using System.Globalization;
using Bunit;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaProgressTests : BunitContext
    {
        [Theory]
        [InlineData(
            NebulaFramework.Plain,
            "nebula-progress nebula-progress--large upload-progress",
            "nebula-progress__indicator nebula-progress__indicator--success upload-progress__indicator")]
        [InlineData(
            NebulaFramework.Bootstrap,
            "progress nebula-progress--large upload-progress",
            "progress-bar bg-success upload-progress__indicator")]
        [InlineData(
            NebulaFramework.Tailwind,
            "w-full overflow-hidden rounded-full bg-gray-200 h-4 upload-progress",
            "h-full rounded-full transition-[width] bg-green-600 upload-progress__indicator")]
        [InlineData(
            NebulaFramework.Bulma,
            "nebula-progress nebula-progress--large upload-progress",
            "nebula-progress__indicator has-background-success upload-progress__indicator")]
        public void Determinate_progress_renders_accessible_semantics_for_every_adapter(
            NebulaFramework framework,
            string rootClasses,
            string indicatorClasses)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaProgress>(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Success)
                .Add(component => component.Size, NebulaSize.Large)
                .Add(component => component.Value, 25)
                .Add(component => component.Max, 200)
                .Add(component => component.Label, "Upload progress")
                .Add(component => component.Class, "upload-progress")
                .Add(component => component.IndicatorClass, "upload-progress__indicator")
                .Add(component => component.Style, "margin-top: 1rem"));

            var root = cut.Find("[role='progressbar']");
            var indicator = cut.Find("[data-nebula-part='indicator']");
            Assert.Equal("Upload progress", root.GetAttribute("aria-label"));
            Assert.Equal("0", root.GetAttribute("aria-valuemin"));
            Assert.Equal("200", root.GetAttribute("aria-valuemax"));
            Assert.Equal("25", root.GetAttribute("aria-valuenow"));
            Assert.Equal(rootClasses, root.GetAttribute("class"));
            Assert.Equal("margin-top: 1rem", root.GetAttribute("style"));
            Assert.Equal("none", root.GetAttribute("data-nebula-state"));
            Assert.Equal(indicatorClasses, indicator.GetAttribute("class"));
            Assert.Equal("width: 12.5%", indicator.GetAttribute("style"));
            Assert.Equal("none", indicator.GetAttribute("data-nebula-state"));
        }

        [Theory]
        [InlineData(
            NebulaFramework.Plain,
            "nebula-progress is-busy",
            "nebula-progress__indicator is-busy")]
        [InlineData(
            NebulaFramework.Bootstrap,
            "progress",
            "progress-bar w-100 progress-bar-striped progress-bar-animated")]
        [InlineData(
            NebulaFramework.Tailwind,
            "w-full overflow-hidden rounded-full bg-gray-200 h-2.5",
            "h-full rounded-full transition-[width] bg-blue-600 w-full animate-pulse")]
        [InlineData(
            NebulaFramework.Bulma,
            "nebula-progress",
            "nebula-progress__indicator has-background-primary is-busy")]
        public void Indeterminate_progress_omits_the_current_value_and_inline_width(
            NebulaFramework framework,
            string rootClasses,
            string indicatorClasses)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaProgress>(parameters => parameters
                .Add(component => component.Indeterminate, true));

            var root = cut.Find("[role='progressbar']");
            var indicator = cut.Find("[data-nebula-part='indicator']");
            Assert.False(root.HasAttribute("aria-valuenow"));
            Assert.Equal("busy", root.GetAttribute("data-nebula-state"));
            Assert.Equal(rootClasses, root.GetAttribute("class"));
            Assert.False(indicator.HasAttribute("style"));
            Assert.Equal("busy", indicator.GetAttribute("data-nebula-state"));
            Assert.Equal(indicatorClasses, indicator.GetAttribute("class"));
        }

        [Theory]
        [InlineData(-10, 100, "0", "width: 0%")]
        [InlineData(150, 100, "100", "width: 100%")]
        [InlineData(1, 3, "1", "width: 33.333%")]
        public void Values_are_clamped_and_percentages_are_invariant(
            int value,
            int max,
            string expectedValue,
            string expectedStyle)
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                var cut = Render<NebulaProgress>(parameters => parameters
                    .Add(component => component.Value, value)
                    .Add(component => component.Max, max));

                Assert.Equal(expectedValue, cut.Find("[role='progressbar']").GetAttribute("aria-valuenow"));
                Assert.Equal(expectedStyle, cut.Find("[data-nebula-part='indicator']").GetAttribute("style"));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Fact]
        public void Parameter_changes_add_and_remove_indeterminate_attributes()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var cut = Render<NebulaProgress>(parameters => parameters
                .Add(component => component.Value, 10));
            var renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Value, 10));

            Assert.Equal(renderCount, cut.RenderCount);

            cut.Render(parameters => parameters
                .Add(component => component.Indeterminate, true));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.False(cut.Find("[role='progressbar']").HasAttribute("aria-valuenow"));
            Assert.False(cut.Find("[data-nebula-part='indicator']").HasAttribute("style"));

            cut.Render(parameters => parameters
                .Add(component => component.Value, 20)
                .Add(component => component.Indeterminate, false));

            Assert.Equal(renderCount + 2, cut.RenderCount);
            Assert.Equal("20", cut.Find("[role='progressbar']").GetAttribute("aria-valuenow"));
            Assert.Equal("width: 20%", cut.Find("[data-nebula-part='indicator']").GetAttribute("style"));
        }

        [Theory]
        [InlineData("", 100, "requires an accessible Label")]
        [InlineData("   ", 100, "requires an accessible Label")]
        [InlineData("Progress", 0, "requires Max to be greater than zero")]
        [InlineData("Progress", -1, "requires Max to be greater than zero")]
        public void Invalid_accessibility_or_range_inputs_are_rejected(
            string label,
            int max,
            string expectedMessage)
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var exception = Assert.Throws<InvalidOperationException>(() =>
                Render<NebulaProgress>(parameters => parameters
                    .Add(component => component.Label, label)
                    .Add(component => component.Max, max)));

            Assert.Contains(expectedMessage, exception.Message);
        }
    }
}
