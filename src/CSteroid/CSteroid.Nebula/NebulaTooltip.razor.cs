using System;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaTooltip : NebulaStyledComponent
    {
        private readonly string _tooltipId = "nebula-tooltip-" + Guid.NewGuid().ToString("N");
        private NebulaClassCache _rootClass;
        private NebulaClassCache _triggerClass;
        private NebulaClassCache _contentClass;
        private string? _renderedText;
        private string? _renderedClass;
        private string? _renderedStyle;
        private string? _renderedTriggerClass;
        private string? _renderedContentClass;
        private RenderFragment? _renderedChildContent;

        [Parameter, EditorRequired]
        public string Text { get; set; } = string.Empty;

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public string? TriggerClass { get; set; }

        [Parameter]
        public string? ContentClass { get; set; }

        protected override NebulaComponent Component => NebulaComponent.Tooltip;

        private string TooltipId => _tooltipId;

        private string RootClasses => ResolvePart(ref _rootClass, NebulaPart.Root, Class);

        private string TriggerClasses => ResolvePart(ref _triggerClass, NebulaPart.Trigger, TriggerClass);

        private string ContentClasses => ResolvePart(ref _contentClass, NebulaPart.Content, ContentClass);

        protected override void OnParametersSet()
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                throw new InvalidOperationException("NebulaTooltip requires Text.");
            }
        }

        protected override bool ShouldRender()
        {
            return AdditionalAttributesMayHaveChanged ||
                !string.Equals(_renderedText, Text, StringComparison.Ordinal) ||
                !string.Equals(_renderedClass, Class, StringComparison.Ordinal) ||
                !string.Equals(_renderedStyle, Style, StringComparison.Ordinal) ||
                !string.Equals(_renderedTriggerClass, TriggerClass, StringComparison.Ordinal) ||
                !string.Equals(_renderedContentClass, ContentClass, StringComparison.Ordinal) ||
                !ReferenceEquals(_renderedChildContent, ChildContent);
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            _renderedText = Text;
            _renderedClass = Class;
            _renderedStyle = Style;
            _renderedTriggerClass = TriggerClass;
            _renderedContentClass = ContentClass;
            _renderedChildContent = ChildContent;
        }

        private string ResolvePart(ref NebulaClassCache cache, NebulaPart part, string? customClass)
        {
            return ResolveClass(
                ref cache,
                part,
                NebulaVariant.None,
                NebulaSize.Default,
                NebulaState.None,
                customClass);
        }
    }
}
