using Bunit;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaSwitchTests : BunitContext
    {
        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-switch", "nebula-switch__input")]
        [InlineData(NebulaFramework.Bootstrap, "form-switch", "form-check-input")]
        [InlineData(NebulaFramework.Tailwind, "items-start", "appearance-none")]
        [InlineData(NebulaFramework.Bulma, "nebula-switch", "nebula-switch__input")]
        public void Switch_renders_a_labelled_switch_for_every_adapter(
            NebulaFramework framework,
            string expectedRootClass,
            string expectedInputClass)
        {
            Services.AddTestNebula(framework);
            var value = true;

            var cut = Render<NebulaSwitch>(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Notifications")
                .Add(component => component.Class, "notifications")
                .Add(component => component.InputClass, "notifications__input"));

            var input = cut.Find("input[role='switch']");
            Assert.True(input.HasAttribute("checked"));
            Assert.Equal(input.Id, cut.Find("label").GetAttribute("for"));
            Assert.Contains(expectedRootClass, cut.Find("[data-nebula-part='root']").GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains(expectedInputClass, input.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Contains("notifications__input", input.GetAttribute("class"), StringComparison.Ordinal);
            Assert.Equal("switch", input.GetAttribute("data-nebula-component"));
        }

        [Fact]
        public async Task Change_updates_the_bound_value()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var bound = true;
            var callback = EventCallback.Factory.Create<bool>(this, value => bound = value);
            var cut = Render<NebulaSwitch>(parameters => parameters
                .Add(component => component.Value, bound)
                .Add(component => component.ValueChanged, callback)
                .Add(component => component.ValueExpression, () => bound)
                .Add(component => component.Label, "Notifications"));

            await cut.Find("input").ChangeAsync(false);

            Assert.False(bound);
            Assert.False(cut.Find("input").HasAttribute("checked"));
        }

        [Fact]
        public void Disabled_switch_is_native_and_exposes_state()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var value = false;

            var cut = Render<NebulaSwitch>(parameters => parameters
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Label, "Notifications")
                .Add(component => component.Disabled, true));

            Assert.True(cut.Find("input").HasAttribute("disabled"));
            Assert.Equal("disabled", cut.Find("input").GetAttribute("data-nebula-state"));
        }
    }
}
