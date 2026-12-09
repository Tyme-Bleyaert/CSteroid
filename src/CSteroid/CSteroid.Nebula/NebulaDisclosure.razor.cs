using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaDisclosure : NebulaStyledComponent
    {
        private readonly string _id = "nebula-disclosure-" + Guid.NewGuid().ToString("N");
        private readonly NebulaDisclosureContext _context;
        private NebulaClassCache _rootClass;
        private NebulaClassCache _triggerClass;
        private NebulaClassCache _contentClass;
        private ElementReference _trigger;
        private bool _renderedOpen;
        private string? _renderedClass;
        private string? _renderedStyle;
        private string? _renderedTriggerClass;
        private string? _renderedContentClass;
        private RenderFragment? _renderedTriggerContent;
        private RenderFragment<NebulaDisclosureContext>? _renderedContentTemplate;

        public NebulaDisclosure()
        {
            _context = new NebulaDisclosureContext(this);
        }

        [Parameter]
        public bool Open { get; set; }

        [Parameter]
        public EventCallback<bool> OpenChanged { get; set; }

        [Parameter]
        public string? TriggerClass { get; set; }

        [Parameter]
        public string? ContentClass { get; set; }

        [Parameter]
        public RenderFragment? TriggerContent { get; set; }

        [Parameter]
        public RenderFragment<NebulaDisclosureContext>? ContentTemplate { get; set; }

        protected override NebulaComponent Component => NebulaComponent.Disclosure;

        private string TriggerId => _id + "-trigger";

        private string ContentId => _id + "-content";

        private NebulaState State => Open ? NebulaState.Expanded : NebulaState.None;

        private string RootClasses => ResolveClass(
            ref _rootClass,
            NebulaPart.Root,
            NebulaVariant.None,
            NebulaSize.Default,
            State,
            Class);

        private string TriggerClasses => ResolveClass(
            ref _triggerClass,
            NebulaPart.Trigger,
            NebulaVariant.None,
            NebulaSize.Default,
            State,
            TriggerClass);

        private string ContentClasses => ResolveClass(
            ref _contentClass,
            NebulaPart.Content,
            NebulaVariant.None,
            NebulaSize.Default,
            State,
            ContentClass);

        protected override bool ShouldRender()
        {
            return AdditionalAttributesMayHaveChanged ||
                _renderedOpen != Open ||
                !string.Equals(_renderedClass, Class, StringComparison.Ordinal) ||
                !string.Equals(_renderedStyle, Style, StringComparison.Ordinal) ||
                !string.Equals(_renderedTriggerClass, TriggerClass, StringComparison.Ordinal) ||
                !string.Equals(_renderedContentClass, ContentClass, StringComparison.Ordinal) ||
                !ReferenceEquals(_renderedTriggerContent, TriggerContent) ||
                !ReferenceEquals(_renderedContentTemplate, ContentTemplate);
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            _renderedOpen = Open;
            _renderedClass = Class;
            _renderedStyle = Style;
            _renderedTriggerClass = TriggerClass;
            _renderedContentClass = ContentClass;
            _renderedTriggerContent = TriggerContent;
            _renderedContentTemplate = ContentTemplate;
        }

        private Task ToggleAsync() => SetOpenAsync(!Open);

        internal Task CloseFromTemplateAsync()
        {
            return InvokeAsync(async () =>
            {
                if (!Open)
                {
                    return;
                }

                Open = false;
                StateHasChanged();
                await _trigger.FocusAsync();
                await OpenChanged.InvokeAsync(false);
            });
        }

        private async Task SetOpenAsync(bool value)
        {
            if (Open == value)
            {
                return;
            }

            Open = value;
            await OpenChanged.InvokeAsync(value);
        }
    }
}
