using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace Nebula.RenderBenchmarks
{
    internal static class InlineButtonRenderer
    {
        internal static string CreateStaticMarkup(string classes, string text)
        {
            return string.Concat(
                "<button type=\"button\" class=\"",
                HtmlEncoder.Default.Encode(classes),
                "\" aria-busy=\"false\" data-nebula-component=\"button\" data-nebula-part=\"root\" data-nebula-state=\"none\">",
                HtmlEncoder.Default.Encode(text),
                "</button>");
        }

        internal static void RenderStatic(RenderTreeBuilder builder, string markup)
        {
            builder.AddMarkupContent(0, markup);
        }

        internal static void Render(
            RenderTreeBuilder builder,
            string classes,
            bool disabled,
            string text,
            EventCallback<MouseEventArgs> onClick)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "type", "button");
            builder.AddAttribute(2, "class", classes);
            builder.AddAttribute(3, "style", (string?)null);
            builder.AddAttribute(4, "disabled", disabled);
            builder.AddAttribute(5, "aria-busy", "false");
            builder.AddAttribute(6, "data-nebula-component", "button");
            builder.AddAttribute(7, "data-nebula-part", "root");
            builder.AddAttribute(8, "data-nebula-state", disabled ? "disabled" : "none");
            builder.AddAttribute(9, "onclick", onClick);
            builder.AddContent(10, text);
            builder.CloseElement();
        }
    }
}
