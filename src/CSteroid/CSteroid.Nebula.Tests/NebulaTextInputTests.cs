using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaTextInputTests : BunitContext
    {
        public NebulaTextInputTests()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
        }

        [Fact]
        public async Task Consumer_binding_updates_on_input_and_preserves_named_part_overrides()
        {
            var cut = Render<TextInputConsumer>();

            var root = cut.Find("[data-nebula-component='text-input'][data-nebula-part='root']");
            var label = cut.Find("label");
            var input = cut.Find("input");
            Assert.Equal("Customer name", label.TextContent.Trim());
            Assert.Equal(input.Id, label.GetAttribute("for"));
            Assert.Equal("Ada Lovelace", input.GetAttribute("placeholder"));
            Assert.Equal("name-help", input.GetAttribute("aria-describedby"));
            Assert.Equal("false", input.GetAttribute("aria-invalid"));
            Assert.Equal(
                "nebula-text-input customer-name",
                root.GetAttribute("class"));
            Assert.Equal(
                "nebula-text-input__label customer-name__label",
                label.GetAttribute("class"));
            Assert.Equal(
                "nebula-text-input__input customer-name__input",
                input.GetAttribute("class"));
            Assert.Equal("--nebula-input-radius: 11px", root.GetAttribute("style"));

            await input.InputAsync("Ada");

            Assert.Equal("Ada", cut.Find("#name-value").TextContent);
            Assert.Equal("none", input.GetAttribute("data-nebula-state"));
        }

        [Fact]
        public async Task EditContext_validation_controls_the_invalid_state()
        {
            var cut = Render<TextInputConsumer>();

            await cut.Find("#validate-name").ClickAsync();

            var input = cut.Find("input");
            Assert.Equal("true", input.GetAttribute("aria-invalid"));
            Assert.Equal("invalid", input.GetAttribute("data-nebula-state"));
            Assert.Contains("is-invalid", input.GetAttribute("class"));
            Assert.Contains("required", cut.Find(".validation-message").TextContent, StringComparison.OrdinalIgnoreCase);

            await input.InputAsync("Grace");

            input = cut.Find("input");
            Assert.Equal("false", input.GetAttribute("aria-invalid"));
            Assert.Equal("none", input.GetAttribute("data-nebula-state"));
            Assert.Empty(cut.FindAll(".validation-message"));
        }

        [Fact]
        public void Disabled_input_exposes_the_combined_state_after_validation()
        {
            var cut = Render<TextInputConsumer>(parameters => parameters
                .Add(component => component.Disabled, true));

            cut.Find("#validate-name").Click();
            cut.Render(parameters => parameters
                .Add(component => component.Disabled, true));

            var input = cut.Find("input");
            Assert.True(input.HasAttribute("disabled"));
            Assert.Equal("disabled invalid", input.GetAttribute("data-nebula-state"));
            Assert.Equal(
                "nebula-text-input is-disabled is-invalid customer-name",
                cut.Find("[data-nebula-part='root']").GetAttribute("class"));
        }

        [Fact]
        public void Additional_attributes_target_the_root_not_the_native_input()
        {
            string? value = null;
            Expression<Func<string?>> valueExpression = () => value;

            var cut = Render<NebulaTextInput>(parameters => parameters
                .Add(component => component.Label, "Customer name")
                .Add(component => component.ValueExpression, valueExpression)
                .AddUnmatched("data-testid", "customer-name")
                .AddUnmatched("title", "Customer details"));

            var root = cut.Find("[data-nebula-component='text-input'][data-nebula-part='root']");
            var input = cut.Find("input");
            Assert.Equal("customer-name", root.GetAttribute("data-testid"));
            Assert.Equal("Customer details", root.GetAttribute("title"));
            Assert.False(input.HasAttribute("data-testid"));
            Assert.False(input.HasAttribute("title"));
        }

        [Fact]
        public void A_visible_label_is_required()
        {
            string? value = null;
            Expression<Func<string?>> valueExpression = () => value;

            var exception = Assert.Throws<InvalidOperationException>(() =>
                Render<NebulaTextInput>(parameters => parameters
                    .Add(component => component.ValueExpression, valueExpression)));

            Assert.Contains("requires a visible Label", exception.Message);
        }
    }
}
