using Bunit;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaStylesTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula.plain")]
        [InlineData(NebulaFramework.Bootstrap, "nebula.bootstrap5")]
        [InlineData(NebulaFramework.Tailwind, "nebula.tailwind4")]
        [InlineData(NebulaFramework.Bulma, "nebula.bulma1")]
        public void Styles_emit_one_link_for_the_registered_profile(
            NebulaFramework framework,
            string assetName)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaStyles>();

            var link = Assert.Single(cut.FindAll("link"));
            Assert.Equal("stylesheet", link.GetAttribute("rel"));
            Assert.Contains("_content/CSteroid.Nebula/css/" + assetName, link.GetAttribute("href"));
        }

        [Fact]
        public void Repeated_parameter_sets_skip_rendering_the_static_link()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var cut = Render<NebulaStyles>();
            var renderCount = cut.RenderCount;

            cut.Render(parameters => { });

            Assert.Equal(renderCount, cut.RenderCount);
            Assert.Single(cut.FindAll("link"));
        }
    }
}
