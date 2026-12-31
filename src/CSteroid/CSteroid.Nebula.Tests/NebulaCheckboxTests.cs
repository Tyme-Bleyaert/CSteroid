using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaCheckboxTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-checkbox", "nebula-checkbox__input")]
        [InlineData(NebulaFramework.Bootstrap, "form-check", "form-check-input")]
        [InlineData(NebulaFramework.Tailwind, "items-start", "accent-blue-600")]
        [InlineData(NebulaFramework.Bulma, "nebula-checkbox", "nebula-checkbox__input")]
        public void Checkbox_renders_a_labelled_native_input_for_every_adapter(
            NebulaFramework framework,
            string expectedRootClass,
            string expectedInputClass)
        {
            Services.AddTestNebula(framework);
            var value = true;

            var cut = Render<NebulaCheckbox>(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Accept terms")
                .Add(component => component.Class, "terms")
                .Add(component => component.LabelClass, "terms__label")
                .Add(component => component.InputClass, "terms__input"));

            var input = cut.Find("input[type='checkbox']");
            var label = cut.Find("label");
            Assert.True(input.HasAttribute("checked"));
            Assert.Equal(input.Id, label.GetAttribute("for"));
            Assert.Equal("Accept terms", label.TextContent.Trim());
            Assert.Contains(expectedRootClass, cut.Find("[data-nebula-part='root']").GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains(expectedInputClass, input.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("terms__input", input.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Equal("checkbox", input.GetAttribute("data-nebula-component"));
            Assert.Equal("none", input.GetAttribute("data-nebula-state"));
        }

        [Fact]
        public async Task Change_updates_the_bound_value()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var bound = false;
            var callback = EventCallback.Factory.Create<bool>(this, value => bound = value);
            var cut = Render<NebulaCheckbox>(parameters => parameters
                .Add(component => component.Value, bound)
                .Add(component => component.ValueChanged, callback)
                .Add(component => component.ValueExpression, () => bound)
                .Add(component => component.Label, "Accept terms"));

            await cut.Find("input").ChangeAsync(true);

            Assert.True(bound);
            Assert.True(cut.Find("input").HasAttribute("checked"));
        }

        [Fact]
        public void Disabled_checkbox_is_native_and_exposes_state()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var value = false;

            var cut = Render<NebulaCheckbox>(parameters => parameters
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Unavailable")
                .Add(component => component.Disabled, true));

            Assert.True(cut.Find("input").HasAttribute("disabled"));
            Assert.Equal("disabled", cut.Find("input").GetAttribute("data-nebula-state"));
        }

        [Fact]
        public void A_visible_label_is_required()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var value = false;

            var exception = Assert.Throws<InvalidOperationException>(() => Render<NebulaCheckbox>(parameters => parameters
                .Add(component => component.ValueExpression, () => value)));

            Assert.Contains("requires a visible Label", exception.Message);
        }
    }
}
