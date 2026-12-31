using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaSelectTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-select", "nebula-select__input")]
        [InlineData(NebulaFramework.Bootstrap, "mb-3", "form-select")]
        [InlineData(NebulaFramework.Tailwind, "space-y-1.5", "w-full")]
        [InlineData(NebulaFramework.Bulma, "field", "nebula-select__input")]
        public void Select_renders_a_labelled_native_control_for_every_adapter(
            NebulaFramework framework,
            string expectedRootClass,
            string expectedInputClass)
        {
            Services.AddTestNebula(framework);
            string? value = "pro";

            var cut = Render<NebulaSelect>(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Plan")
                .Add(component => component.Placeholder, "Choose a plan")
                .Add(component => component.Class, "plan-select")
                .Add(component => component.InputClass, "plan-select__input")
                .AddChildContent("<option value='basic'>Basic</option><option value='pro'>Pro</option>"));

            var input = cut.Find("select");
            var options = cut.FindAll("option");
            Assert.Equal(3, options.Count);
            Assert.True(options[0].HasAttribute("disabled"));
            Assert.Equal("Choose a plan", options[0].TextContent);
            Assert.Equal("pro", input.GetAttribute("value"));
            Assert.Equal(input.Id, cut.Find("label").GetAttribute("for"));
            Assert.Contains(expectedRootClass, cut.Find("[data-nebula-part='root']").GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains(expectedInputClass, input.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("plan-select__input", input.GetAttribute("class"), StringComparison.Ordinal);
        }

        [Fact]
        public async Task Change_updates_the_bound_value()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var bound = "basic";
            var callback = EventCallback.Factory.Create<string?>(this, value => bound = value);
            var cut = Render<NebulaSelect>(parameters => parameters
                .Add(component => component.Value, bound)
                .Add(component => component.ValueChanged, callback)
                .Add(component => component.ValueExpression, () => bound)
                .Add(component => component.Label, "Plan")
                .AddChildContent("<option value='basic'>Basic</option><option value='pro'>Pro</option>"));

            await cut.Find("select").ChangeAsync("pro");

            Assert.Equal("pro", bound);
            Assert.Equal("pro", cut.Find("select").GetAttribute("value"));
        }
    }
}
