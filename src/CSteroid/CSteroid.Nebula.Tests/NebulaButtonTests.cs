using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaButtonTests : BunitContext
    {
        [Fact]
        public void Button_renders_semantic_hooks_content_and_instance_overrides()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Primary)
                .Add(component => component.Size, NebulaSize.Large)
                .Add(component => component.Class, "save-action")
                .Add(component => component.Style, "--nebula-radius: .5rem")
                .Add(
                    component => component.ChildContent,
                    builder => builder.AddContent(0, "Save changes")));

            var button = cut.Find("button");
            Assert.Equal("Save changes", button.TextContent.Trim());
            Assert.Equal("button", button.GetAttribute("type"));
            Assert.Equal("button", button.GetAttribute("data-nebula-component"));
            Assert.Equal("root", button.GetAttribute("data-nebula-part"));
            Assert.Equal("none", button.GetAttribute("data-nebula-state"));
            Assert.Equal(
                "nebula-button nebula-button--primary nebula-button--large save-action",
                button.GetAttribute("class"));
            Assert.Equal("--nebula-radius: .5rem", button.GetAttribute("style"));
        }

        [Fact]
        public void Text_renders_without_a_render_fragment()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Text, "Save changes"));

            Assert.Equal("Save changes", cut.Find("button").TextContent.Trim());
            Assert.Null(cut.Instance.AdditionalAttributes);
        }

        [Fact]
        public void Unmatched_attributes_are_captured_and_rendered_on_the_root()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Text, "Save")
                .AddUnmatched("data-testid", "save-button")
                .AddUnmatched("title", "Save changes")
                .AddUnmatched("type", "submit"));

            var button = cut.Find("button");
            Assert.Equal("save-button", button.GetAttribute("data-testid"));
            Assert.Equal("Save changes", button.GetAttribute("title"));
            Assert.Equal("button", button.GetAttribute("type"));
            Assert.Equal(3, cut.Instance.AdditionalAttributes!.Count);
        }

        [Fact]
        public void Nebula_owned_attributes_win_over_additional_attributes()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Text, "Save")
                .Add(component => component.Class, "save-action")
                .Add(component => component.Style, "color: red")
                .Add(component => component.AdditionalAttributes, new Dictionary<string, object>
                {
                    ["class"] = "consumer-class",
                    ["style"] = "color: blue",
                    ["data-nebula-component"] = "consumer",
                    ["data-nebula-state"] = "consumer"
                }));

            var button = cut.Find("button");
            Assert.Equal("nebula-button save-action", button.GetAttribute("class"));
            Assert.Equal("color: red", button.GetAttribute("style"));
            Assert.Equal("button", button.GetAttribute("data-nebula-component"));
            Assert.Equal("none", button.GetAttribute("data-nebula-state"));
        }

        [Fact]
        public void Additional_attribute_updates_and_removal_trigger_a_render()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var attributes = new Dictionary<string, object> { ["data-testid"] = "before" };
            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Text, "Save")
                .Add(component => component.AdditionalAttributes, attributes));
            var renderCount = cut.RenderCount;
            attributes["data-testid"] = "after";

            cut.Render(parameters => parameters
                .Add(component => component.Text, "Save")
                .Add(component => component.AdditionalAttributes, attributes));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal("after", cut.Find("button").GetAttribute("data-testid"));
            renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Text, "Save")
                .Add(
                    component => component.AdditionalAttributes,
                    (IReadOnlyDictionary<string, object>?)null));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.False(cut.Find("button").HasAttribute("data-testid"));
        }

        [Fact]
        public async Task Static_render_without_a_click_handler_omits_the_onclick_attribute()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            await using var renderer = new HtmlRenderer(Services, NullLoggerFactory.Instance);

            var html = await renderer.Dispatcher.InvokeAsync(async () =>
            {
                var content = await renderer.RenderComponentAsync<NebulaButton>(
                    ParameterView.FromDictionary(new Dictionary<string, object?>
                    {
                        [nameof(NebulaButton.Text)] = "Save changes"
                    }));
                return content.ToHtmlString();
            });

            Assert.Contains("Save changes", html);
            Assert.DoesNotContain("onclick", html, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ChildContent_takes_precedence_over_text()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Text, "Ignored")
                .Add(
                    component => component.ChildContent,
                    builder => builder.AddContent(0, "Save changes")));

            Assert.Equal("Save changes", cut.Find("button").TextContent.Trim());
        }


        [Fact]
        public void Unchanged_text_does_not_render_the_button_again()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Text, "Save changes"));
            var renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.Text, "Save changes"));

            Assert.Equal(renderCount, cut.RenderCount);
        }

        [Fact]
        public async Task Click_invokes_the_consumer_callback()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var clicks = 0;
            var cut = Render<NebulaButton>(parameters => parameters
                .Add(
                    component => component.OnClick,
                    EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks++))
                .Add(
                    component => component.ChildContent,
                    builder => builder.AddContent(0, "Save")));

            await cut.Find("button").ClickAsync(new MouseEventArgs());
            cut.Render(parameters => parameters
                .Add(
                    component => component.ChildContent,
                    builder => builder.AddContent(0, "Save again")));
            await cut.Find("button").ClickAsync(new MouseEventArgs());

            Assert.Equal(2, clicks);
        }

        [Fact]
        public async Task Adding_and_removing_a_click_handler_renders_and_updates_dispatch()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var clicks = 0;
            var callback = EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks++);
            var cut = Render<NebulaButton>();
            var renderCount = cut.RenderCount;
            await Assert.ThrowsAsync<MissingEventHandlerException>(() =>
                cut.Find("button").ClickAsync(new MouseEventArgs()));

            cut.Render(parameters => parameters
                .Add(component => component.OnClick, callback));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            await cut.Find("button").ClickAsync(new MouseEventArgs());
            Assert.Equal(1, clicks);
            renderCount = cut.RenderCount;

            cut.Render(parameters => parameters
                .Add(component => component.OnClick, default(EventCallback<MouseEventArgs>)));

            Assert.Equal(renderCount + 1, cut.RenderCount);
            await Assert.ThrowsAsync<MissingEventHandlerException>(() =>
                cut.Find("button").ClickAsync(new MouseEventArgs()));
            Assert.Equal(1, clicks);
        }

        [Fact]
        public async Task Disabled_button_does_not_invoke_the_consumer_callback()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var clicks = 0;
            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Disabled, true)
                .Add(
                    component => component.OnClick,
                    EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks++)));

            var button = cut.Find("button");
            Assert.True(button.HasAttribute("disabled"));
            Assert.Equal("disabled", button.GetAttribute("data-nebula-state"));
            await button.ClickAsync(new MouseEventArgs());

            Assert.Equal(0, clicks);
        }

        [Fact]
        public async Task Busy_button_is_disabled_and_does_not_invoke_the_callback()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var clicks = 0;
            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Busy, true)
                .Add(
                    component => component.OnClick,
                    EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks++)));

            var button = cut.Find("button");
            Assert.True(button.HasAttribute("disabled"));
            Assert.Equal("true", button.GetAttribute("aria-busy"));
            Assert.Equal("busy", button.GetAttribute("data-nebula-state"));
            Assert.Equal("nebula-button is-busy", button.GetAttribute("class"));
            await button.ClickAsync(new MouseEventArgs());

            Assert.Equal(0, clicks);
        }

        [Fact]
        public void Disabled_and_busy_states_have_a_stable_combined_hook()
        {
            Services.AddTestNebula(NebulaFramework.Plain);

            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Disabled, true)
                .Add(component => component.Busy, true));

            var button = cut.Find("button");
            Assert.Equal("disabled busy", button.GetAttribute("data-nebula-state"));
            Assert.Equal("nebula-button is-disabled is-busy", button.GetAttribute("class"));
        }

        [Fact]
        public void Parameter_changes_update_the_semantic_class_and_state()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            var cut = Render<NebulaButton>(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Primary));

            cut.Render(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Danger)
                .Add(component => component.Disabled, true));

            var button = cut.Find("button");
            Assert.Equal(
                "nebula-button nebula-button--danger is-disabled",
                button.GetAttribute("class"));
            Assert.Equal("disabled", button.GetAttribute("data-nebula-state"));
        }

        [Fact]
        public void Unchanged_class_inputs_reuse_the_cached_result()
        {
            var profile = new CountingProfile();
            Services.AddSingleton<INebulaProfile>(profile);
            var cut = Render<NebulaButton>(parameters => parameters
                .Add(
                    component => component.ChildContent,
                    builder => builder.AddContent(0, "Before")));

            cut.Render(parameters => parameters
                .Add(
                    component => component.ChildContent,
                    builder => builder.AddContent(0, "After")));

            Assert.Equal("After", cut.Find("button").TextContent.Trim());
            Assert.Equal(1, profile.ResolveCount);

            cut.Render(parameters => parameters
                .Add(component => component.Variant, NebulaVariant.Primary));

            Assert.Equal(2, profile.ResolveCount);
        }


        private sealed class CountingProfile : INebulaProfile
        {
            public int ResolveCount { get; private set; }

            public NebulaFramework Framework => NebulaFramework.Plain;

            public string StylesheetPath => "unused.css";

            public string ResolveClass(in NebulaClassKey key, string? customClass)
            {
                ResolveCount++;
                return "resolved";
            }
        }
    }
}
