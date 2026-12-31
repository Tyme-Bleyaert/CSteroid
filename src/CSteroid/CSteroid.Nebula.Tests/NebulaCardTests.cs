using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaCardTests : BunitContext
    {
        [Theory]
        [InlineData(
            NebulaFramework.Plain,
            "nebula-card account-card",
            "nebula-card__header account-card__header",
            "nebula-card__content account-card__content",
            "nebula-card__footer account-card__footer")]
        [InlineData(
            NebulaFramework.Bootstrap,
            "card account-card",
            "card-header account-card__header",
            "card-body account-card__content",
            "card-footer account-card__footer")]
        [InlineData(
            NebulaFramework.Tailwind,
            "overflow-hidden rounded-lg border border-gray-200 bg-white text-gray-900 shadow-sm account-card",
            "border-b border-gray-200 bg-gray-50 px-4 py-3 font-medium account-card__header",
            "px-4 py-4 account-card__content",
            "border-t border-gray-200 bg-gray-50 px-4 py-3 account-card__footer")]
        [InlineData(
            NebulaFramework.Bulma,
            "card account-card",
            "card-header account-card__header",
            "card-content account-card__content",
            "card-footer account-card__footer")]
        public void Card_renders_all_parts_for_every_adapter(
            NebulaFramework framework,
            string rootClasses,
            string headerClasses,
            string contentClasses,
            string footerClasses)
        {
            Services.AddTestNebula(framework);

            var cut = Render<NebulaCard>(parameters => parameters
                .Add(component => component.Class, "account-card")
                .Add(component => component.Style, "--nebula-card-radius: 17px")
                .Add(component => component.HeaderClass, "account-card__header")
                .Add(component => component.ContentClass, "account-card__content")
                .Add(component => component.FooterClass, "account-card__footer")
                .Add(component => component.Header, TextFragment("Account"))
                .Add(component => component.ChildContent, TextFragment("Ada Lovelace"))
                .Add(component => component.Footer, TextFragment("Active")));

            var root = cut.Find("[data-nebula-component='card'][data-nebula-part='root']");
            Assert.Equal(rootClasses, root.GetAttribute("class"));
            Assert.Equal("--nebula-card-radius: 17px", root.GetAttribute("style"));
            Assert.Collection(
                root.Children,
                header => Assert.Equal("header", header.GetAttribute("data-nebula-part")),
                content => Assert.Equal("content", content.GetAttribute("data-nebula-part")),
                footer => Assert.Equal("footer", footer.GetAttribute("data-nebula-part")));
            Assert.Equal(headerClasses, cut.Find("[data-nebula-part='header']").GetAttribute("class"));
            Assert.Equal(contentClasses, cut.Find("[data-nebula-part='content']").GetAttribute("class"));
            Assert.Equal(footerClasses, cut.Find("[data-nebula-part='footer']").GetAttribute("class"));
            Assert.Equal("Account", cut.Find("[data-nebula-part='header']").TextContent.Trim());
            Assert.Equal("Ada Lovelace", cut.Find("[data-nebula-part='content']").TextContent.Trim());
            Assert.Equal("Active", cut.Find("[data-nebula-part='footer']").TextContent.Trim());
        }

        [Fact]
        public void Header_and_footer_are_optional()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaCard>(parameters => parameters
                .Add(component => component.ChildContent, TextFragment("Body")));

            Assert.Empty(cut.FindAll("[data-nebula-part='header']"));
            Assert.Empty(cut.FindAll("[data-nebula-part='footer']"));
            Assert.Equal("Body", cut.Find("[data-nebula-part='content']").TextContent.Trim());
        }

        [Fact]
        public void Unchanged_templates_skip_rendering_and_part_changes_render()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var header = TextFragment("Account");
            var body = TextFragment("Ada Lovelace");
            var cut = Render<NebulaCard>(parameters => parameters
                .Add(component => component.Header, header)
                .Add(component => component.ChildContent, body));
            var renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Header, header)
                .Add(component => component.ChildContent, body));

            Assert.Equal(renderCount, cut.RenderCount);

            cut.Render(parameters => parameters
                .Add(component => component.Header, header)
                .Add(component => component.ChildContent, body)
                .Add(component => component.ContentClass, "account-card__content"));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal(
                "nebula-card__content account-card__content",
                cut.Find("[data-nebula-part='content']").GetAttribute("class"));
        }

        private static RenderFragment TextFragment(string text)
        {
            return builder => builder.AddContent(0, text);
        }
    }
}
