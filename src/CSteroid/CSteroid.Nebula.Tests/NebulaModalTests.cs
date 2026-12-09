using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CSteroid.Nebula.Tests
{
    public sealed class NebulaModalTests : BunitContext
    {
        private const string ModulePath = "./_content/CSteroid.Nebula/NebulaModal.razor.js";

        public NebulaModalTests()
        {
            Services.AddTestNebula(NebulaFramework.Plain);
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [Fact]
        public void Open_modal_renders_accessible_named_parts_and_overrides()
        {
            var module = JSInterop.SetupModule(ModulePath);

            var cut = Render<ModalConsumer>();

            var root = cut.Find("[data-nebula-component='modal'][data-nebula-part='root']");
            var backdrop = cut.Find("[data-nebula-part='backdrop']");
            var dialog = cut.Find("[role='dialog']");
            Assert.False(root.HasAttribute("hidden"));
            Assert.Equal("open", root.GetAttribute("data-nebula-state"));
            Assert.Equal("open", backdrop.GetAttribute("data-nebula-state"));
            Assert.Equal("open", dialog.GetAttribute("data-nebula-state"));
            Assert.Equal("true", dialog.GetAttribute("aria-modal"));
            Assert.Equal("Edit customer", dialog.GetAttribute("aria-label"));
            Assert.Equal("nebula-modal is-open customer-modal", root.GetAttribute("class"));
            Assert.Equal("nebula-modal__backdrop customer-modal__backdrop", backdrop.GetAttribute("class"));
            Assert.Equal("nebula-modal__dialog customer-modal__dialog", dialog.GetAttribute("class"));
            Assert.Equal("--nebula-modal-radius: 17px", root.GetAttribute("style"));
            Assert.Single(module.Invocations, invocation => invocation.Identifier == "attach");
        }

        [Fact]
        public async Task Escape_and_backdrop_use_the_same_two_way_close_binding()
        {
            JSInterop.SetupModule(ModulePath);
            var cut = Render<ModalConsumer>();

            await cut.Find("[role='dialog']").TriggerEventAsync(
                "onkeydown",
                new KeyboardEventArgs { Key = "Escape" });

            var root = cut.Find("[data-nebula-component='modal'][data-nebula-part='root']");
            Assert.True(root.HasAttribute("hidden"));
            Assert.Equal("none", root.GetAttribute("data-nebula-state"));
            Assert.Equal("False", cut.Find("#modal-open").TextContent);

            await cut.Find("#open-modal").ClickAsync(new MouseEventArgs());
            await cut.Find("[data-nebula-part='backdrop']").ClickAsync(new MouseEventArgs());

            Assert.True(root.HasAttribute("hidden"));
            Assert.Equal("False", cut.Find("#modal-open").TextContent);
        }

        [Fact]
        public async Task Close_policies_leave_typed_content_close_available()
        {
            JSInterop.SetupModule(ModulePath);
            var cut = Render<ModalConsumer>(parameters => parameters
                .Add(component => component.CloseOnEscape, false)
                .Add(component => component.CloseOnBackdrop, false));

            await cut.Find("[role='dialog']").TriggerEventAsync(
                "onkeydown",
                new KeyboardEventArgs { Key = "Escape" });
            await cut.Find("[data-nebula-part='backdrop']").ClickAsync(new MouseEventArgs());
            Assert.Equal("True", cut.Find("#modal-open").TextContent);

            await cut.Find("#modal-done").ClickAsync(new MouseEventArgs());

            Assert.Equal("False", cut.Find("#modal-open").TextContent);
            Assert.True(cut.Find("[data-nebula-component='modal'][data-nebula-part='root']").HasAttribute("hidden"));
        }

        [Fact]
        public void An_accessible_name_is_required()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => Render<NebulaModal>());

            Assert.Contains("requires an AccessibleName", exception.Message);
        }

        [Fact]
        public async Task Close_updates_the_consumer_visible_state_before_an_async_callback_completes()
        {
            JSInterop.SetupModule(ModulePath);
            var closeEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseClose = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var cut = Render<NebulaModal>(parameters => parameters
                .Add(component => component.Open, true)
                .Add(component => component.AccessibleName, "Edit customer")
                .Add(
                    component => component.OpenChanged,
                    EventCallback.Factory.Create<bool>(this, async _ =>
                    {
                        closeEntered.SetResult();
                        await releaseClose.Task;
                    })));

            var dispatch = cut.Find("[role='dialog']").TriggerEventAsync(
                "onkeydown",
                new KeyboardEventArgs { Key = "Escape" });
            await closeEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(cut.Find("[data-nebula-component='modal'][data-nebula-part='root']").HasAttribute("hidden"));

            releaseClose.SetResult();
            await dispatch;
        }

        [Fact]
        public async Task Template_close_after_disposal_is_a_no_op()
        {
            JSInterop.SetupModule(ModulePath);
            NebulaModalContext? context = null;
            var cut = Render<NebulaModal>(parameters => parameters
                .Add(component => component.Open, true)
                .Add(component => component.AccessibleName, "Edit customer")
                .Add(
                    component => component.ChildContent,
                    current => builder =>
                    {
                        context = current;
                        builder.AddContent(0, "Modal content");
                    }));

            await cut.Instance.DisposeAsync();
            await context!.CloseAsync();

            Assert.True(cut.Instance.Open);
        }

        [Fact]
        public void Steady_state_renders_do_not_repeat_browser_attach()
        {
            var module = JSInterop.SetupModule(ModulePath);
            var cut = Render<NebulaModal>(parameters => parameters
                .Add(component => component.Open, true)
                .Add(component => component.AccessibleName, "Edit customer"));

            cut.Render(parameters => parameters
                .Add(component => component.Open, true)
                .Add(component => component.AccessibleName, "Edit customer"));
            cut.Render(parameters => parameters
                .Add(component => component.Open, true)
                .Add(component => component.AccessibleName, "Edit account"));

            Assert.Single(module.Invocations, invocation => invocation.Identifier == "attach");
            Assert.Equal("Edit account", cut.Find("[role='dialog']").GetAttribute("aria-label"));
        }

        [Fact]
        public async Task Disposal_detaches_an_attached_dialog()
        {
            var module = JSInterop.SetupModule(ModulePath);
            var cut = Render<ModalConsumer>();
            var modal = cut.FindComponent<NebulaModal>();

            await modal.Instance.DisposeAsync();

            Assert.Single(module.Invocations, invocation => invocation.Identifier == "detach");
            await modal.Instance.DisposeAsync();
            Assert.Single(module.Invocations, invocation => invocation.Identifier == "detach");
        }
    }
}
