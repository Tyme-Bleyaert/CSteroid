using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components.Rendering;

namespace Nebula.BrowserBenchmarks.Client
{
    public static class BenchmarkButtonRenderer
    {
        public static string CreateStaticMarkup(string classes, string text, bool disabled)
        {
            return string.Concat(
                "<button type=\"button\" class=\"",
                HtmlEncoder.Default.Encode(classes),
                "\" aria-busy=\"false\" data-nebula-component=\"button\" data-nebula-part=\"root\" data-nebula-state=\"",
                disabled ? "disabled" : "none",
                "\"",
                disabled ? " disabled" : null,
                ">",
                HtmlEncoder.Default.Encode(text),
                "</button>");
        }

        public static void RenderStatic(RenderTreeBuilder builder, string markup)
        {
            builder.AddMarkupContent(0, markup);
        }

        public static void Render(RenderTreeBuilder builder, BenchmarkRow row)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "type", "button");
            builder.AddAttribute(2, "class", row.Classes);
            builder.AddAttribute(3, "style", (string?)null);
            builder.AddAttribute(4, "disabled", row.Disabled);
            builder.AddAttribute(5, "aria-busy", "false");
            builder.AddAttribute(6, "data-nebula-component", "button");
            builder.AddAttribute(7, "data-nebula-part", "root");
            builder.AddAttribute(8, "data-nebula-state", row.Disabled ? "disabled" : "none");
            builder.AddContent(9, row.Text);
            builder.CloseElement();
        }
    }
}
