using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaTextAreaTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-text-area", "nebula-text-area__input")]
        [InlineData(NebulaFramework.Bootstrap, "mb-3", "form-control")]
        [InlineData(NebulaFramework.Tailwind, "space-y-1.5", "resize-y")]
        [InlineData(NebulaFramework.Bulma, "field", "textarea")]
        public void Text_area_renders_a_labelled_control_for_every_adapter(
            NebulaFramework framework,
            string expectedRootClass,
            string expectedInputClass)
        {
            Services.AddTestNebula(framework);
            string? value = "Initial notes";

            var cut = Render<NebulaTextArea>(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Customer notes")
                .Add(component => component.Placeholder, "Add notes")
                .Add(component => component.Rows, 5)
                .Add(component => component.DescribedBy, "notes-help")
                .Add(component => component.Class, "notes")
                .Add(component => component.InputClass, "notes__input"));

            var input = cut.Find("textarea");
            Assert.Equal("Initial notes", input.GetAttribute("value"));
            Assert.Equal("5", input.GetAttribute("rows"));
            Assert.Equal("Add notes", input.GetAttribute("placeholder"));
            Assert.Equal("notes-help", input.GetAttribute("aria-describedby"));
            Assert.Equal(input.Id, cut.Find("label").GetAttribute("for"));
            Assert.Contains(expectedRootClass, cut.Find("[data-nebula-part='root']").GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains(expectedInputClass, input.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("notes__input", input.GetAttribute("class"), StringComparison.Ordinal);
        }

        [Fact]
        public async Task Input_updates_the_bound_value()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var bound = "";
            var callback = EventCallback.Factory.Create<string?>(this, value => bound = value);
            var cut = Render<NebulaTextArea>(parameters => parameters
                .Add(component => component.Value, bound)
                .Add(component => component.ValueChanged, callback)
                .Add(component => component.ValueExpression, () => bound)
                .Add(component => component.Label, "Customer notes"));

            await cut.Find("textarea").InputAsync("Preferred email");

            Assert.Equal("Preferred email", bound);
            Assert.Equal("Preferred email", cut.Find("textarea").GetAttribute("value"));
        }

        [Fact]
        public void An_external_value_change_updates_the_rendered_value()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            string? value = "Initial notes";
            var cut = Render<NebulaTextArea>(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Customer notes"));

            value = "Replacement notes";
            cut.Render(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Customer notes"));

            Assert.Equal("Replacement notes", cut.Find("textarea").GetAttribute("value"));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Rows_must_be_positive(int rows)
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            string? value = null;

            var exception = Assert.Throws<InvalidOperationException>(() => Render<NebulaTextArea>(parameters => parameters
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Customer notes")
                .Add(component => component.Rows, rows)));

            Assert.Contains("requires Rows to be greater than zero", exception.Message);
        }
    }
}
