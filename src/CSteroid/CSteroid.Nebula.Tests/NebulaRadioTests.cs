using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaRadioTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-radio", "nebula-radio__input")]
        [InlineData(NebulaFramework.Bootstrap, "form-check", "form-check-input")]
        [InlineData(NebulaFramework.Tailwind, "items-start", "rounded-full")]
        [InlineData(NebulaFramework.Bulma, "nebula-radio", "nebula-radio__input")]
        public void Radio_renders_grouping_and_selection_for_every_adapter(
            NebulaFramework framework,
            string expectedRootClass,
            string expectedInputClass)
        {
            Services.AddTestNebula(framework);
            string? value = "pro";

            var cut = Render<NebulaRadio>(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Option, "pro")
                .Add(component => component.Name, "plan")
                .Add(component => component.Label, "Pro plan")
                .Add(component => component.InputClass, "plan__input"));

            var input = cut.Find("input[type='radio']");
            Assert.True(input.HasAttribute("checked"));
            Assert.Equal("plan", input.GetAttribute("name"));
            Assert.Equal("pro", input.GetAttribute("value"));
            Assert.Equal(input.Id, cut.Find("label").GetAttribute("for"));
            Assert.Contains(expectedRootClass, cut.Find("[data-nebula-part='root']").GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains(expectedInputClass, input.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("plan__input", input.GetAttribute("class"), StringComparison.Ordinal);
        }

        [Fact]
        public async Task Selecting_the_radio_updates_the_shared_value()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var bound = "basic";
            var callback = EventCallback.Factory.Create<string?>(this, value => bound = value);
            var cut = Render<NebulaRadio>(parameters => parameters
                .Add(component => component.Value, bound)
                .Add(component => component.ValueChanged, callback)
                .Add(component => component.ValueExpression, () => bound)
                .Add(component => component.Option, "pro")
                .Add(component => component.Name, "plan")
                .Add(component => component.Label, "Pro plan"));

            await cut.Find("input").ChangeAsync("pro");

            Assert.Equal("pro", bound);
            Assert.True(cut.Find("input").HasAttribute("checked"));
        }

        [Theory]
        [InlineData("", "pro")]
        [InlineData("plan", "")]
        public void Group_name_and_option_are_required(string name, string option)
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            string? value = null;

            var exception = Assert.Throws<InvalidOperationException>(() => Render<NebulaRadio>(parameters => parameters
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Name, name)
                .Add(component => component.Option, option)
                .Add(component => component.Label, "Plan")));

            Assert.Contains(name.Length == 0 ? "requires a group Name" : "requires an Option value", exception.Message);
        }
    }
}
