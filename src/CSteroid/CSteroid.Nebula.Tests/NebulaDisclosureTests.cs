using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaDisclosureTests : BunitContext
    {
        public NebulaDisclosureTests()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
        }

        [Fact]
        public void Closed_disclosure_has_linked_trigger_and_hidden_region()
        {
            var cut = RenderDisclosure(open: false);

            var trigger = cut.Find("[data-nebula-part='trigger']");
            var content = cut.Find("[data-nebula-part='content']");
            Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
            Assert.Equal(content.Id, trigger.GetAttribute("aria-controls"));
            Assert.Equal(trigger.Id, content.GetAttribute("aria-labelledby"));
            Assert.Equal("region", content.GetAttribute("role"));
            Assert.True(content.HasAttribute("hidden"));
            Assert.Equal("none", trigger.GetAttribute("data-nebula-state"));
        }

        [Fact]
        public async Task Trigger_toggles_open_state_and_notifies_the_consumer()
        {
            var notifications = new List<bool>();
            var cut = RenderDisclosure(open: false, notifications.Add);

            await cut.Find("[data-nebula-part='trigger']").ClickAsync(new MouseEventArgs());

            var trigger = cut.Find("[data-nebula-part='trigger']");
            var content = cut.Find("[data-nebula-part='content']");
            Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
            Assert.False(content.HasAttribute("hidden"));
            Assert.Equal("expanded", content.GetAttribute("data-nebula-state"));
            Assert.Equal(new[] { true }, notifications);

            await trigger.ClickAsync(new MouseEventArgs());

            Assert.Equal("false", cut.Find("[data-nebula-part='trigger']").GetAttribute("aria-expanded"));
            Assert.True(cut.Find("[data-nebula-part='content']").HasAttribute("hidden"));
            Assert.Equal(new[] { true, false }, notifications);
        }

        [Fact]
        public async Task Typed_content_template_can_close_the_disclosure()
        {
            var notifications = new List<bool>();
            var cut = RenderDisclosure(open: true, notifications.Add);
            var content = cut.Find("[data-nebula-part='content']");
            Assert.Contains("Panel is open", content.TextContent);

            await cut.Find("#close-panel").ClickAsync(new MouseEventArgs());

            content = cut.Find("[data-nebula-part='content']");
            Assert.True(content.HasAttribute("hidden"));
            Assert.Contains("Panel is closed", content.TextContent);
            Assert.Equal(new[] { false }, notifications);
        }

        [Fact]
        public void Root_and_named_part_classes_do_not_replace_adapter_classes()
        {
            var cut = Render<NebulaDisclosure>(parameters => parameters
                .Add(component => component.Open, true)
                .Add(component => component.Class, "shipping")
                .Add(component => component.TriggerClass, "shipping__trigger")
                .Add(component => component.ContentClass, "shipping__content")
                .Add(component => component.Style, "--nebula-radius: .5rem")
                .Add(
                    component => component.TriggerContent,
                    builder => builder.AddContent(0, "Shipping"))
                .Add(
                    component => component.ContentTemplate,
                    context => builder => builder.AddContent(0, "Free returns")));

            Assert.Equal(
                "nebula-disclosure is-expanded shipping",
                cut.Find("[data-nebula-part='root']").GetAttribute("class"));
            Assert.Equal(
                "nebula-disclosure__trigger shipping__trigger",
                cut.Find("[data-nebula-part='trigger']").GetAttribute("class"));
            Assert.Equal(
                "nebula-disclosure__content is-expanded shipping__content",
                cut.Find("[data-nebula-part='content']").GetAttribute("class"));
            Assert.Equal(
                "--nebula-radius: .5rem",
                cut.Find("[data-nebula-part='root']").GetAttribute("style"));
        }

        [Fact]
        public void Parent_parameter_updates_control_the_region()
        {
            var cut = RenderDisclosure(open: true);

            cut.Render(parameters => parameters
                .Add(component => component.Open, false));

            Assert.Equal(
                "false",
                cut.Find("[data-nebula-part='trigger']").GetAttribute("aria-expanded"));
            Assert.True(cut.Find("[data-nebula-part='content']").HasAttribute("hidden"));
        }

        [Fact]
        public void Unchanged_inputs_skip_rendering_and_open_changes_update_the_region()
        {
            RenderFragment triggerContent = builder => builder.AddContent(0, "Details");
            RenderFragment<NebulaDisclosureContext> contentTemplate = context => builder =>
                builder.AddContent(0, context.IsOpen ? "Panel is open" : "Panel is closed");
            var cut = Render<NebulaDisclosure>(parameters => parameters
                .Add(component => component.Open, false)
                .Add(component => component.TriggerContent, triggerContent)
                .Add(component => component.ContentTemplate, contentTemplate));
            var renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Open, false)
                .Add(component => component.TriggerContent, triggerContent)
                .Add(component => component.ContentTemplate, contentTemplate));

            Assert.Equal(renderCount, cut.RenderCount);

            cut.Render(parameters => parameters
                .Add(component => component.Open, true)
                .Add(component => component.TriggerContent, triggerContent)
                .Add(component => component.ContentTemplate, contentTemplate));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal(
                "true",
                cut.Find("[data-nebula-part='trigger']").GetAttribute("aria-expanded"));
            Assert.Contains(
                "Panel is open",
                cut.Find("[data-nebula-part='content']").TextContent,
                StringComparison.Ordinal);
        }

        private IRenderedComponent<NebulaDisclosure> RenderDisclosure(
            bool open,
            Action<bool>? onChanged = null)
        {
            return Render<NebulaDisclosure>(parameters =>
            {
                parameters
                    .Add(component => component.Open, open)
                    .Add(
                        component => component.TriggerContent,
                        builder => builder.AddContent(0, "Shipping and returns"))
                    .Add(
                        component => component.ContentTemplate,
                        context => builder =>
                        {
                            builder.OpenElement(0, "span");
                            builder.AddContent(
                                1,
                                context.IsOpen ? "Panel is open" : "Panel is closed");
                            builder.CloseElement();
                            builder.OpenElement(2, "button");
                            builder.AddAttribute(3, "id", "close-panel");
                            builder.AddAttribute(4, "type", "button");
                            builder.AddAttribute(
                                5,
                                "onclick",
                                EventCallback.Factory.Create<MouseEventArgs>(
                                    this,
                                    context.CloseAsync));
                            builder.AddContent(6, "Close");
                            builder.CloseElement();
                        });

                if (onChanged is not null)
                {
                    parameters.Add(
                        component => component.OpenChanged,
                        EventCallback.Factory.Create<bool>(this, onChanged));
                }
            });
        }
    }
}
