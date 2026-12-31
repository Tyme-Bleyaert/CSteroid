using System;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaAlert : NebulaStyledComponent
    {
        private NebulaClassCache _rootClass;
        private NebulaVariant _renderedVariant;
        private string? _renderedClass;
        private string? _renderedStyle;
        private string? _renderedText;
        private RenderFragment? _renderedChildContent;

        [Parameter]
        public NebulaVariant Variant { get; set; }

        [Parameter]
        public string? Text { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        protected override NebulaComponent Component => NebulaComponent.Alert;

        private string RootClasses => ResolveClass(
            ref _rootClass,
            NebulaPart.Root,
            Variant,
            NebulaSize.Default,
            NebulaState.None,
            Class);

        protected override bool ShouldRender()
        {
            return AdditionalAttributesMayHaveChanged ||
                _renderedVariant != Variant ||
                !string.Equals(_renderedClass, Class, StringComparison.Ordinal) ||
                !string.Equals(_renderedStyle, Style, StringComparison.Ordinal) ||
                !string.Equals(_renderedText, Text, StringComparison.Ordinal) ||
                !ReferenceEquals(_renderedChildContent, ChildContent);
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            _renderedVariant = Variant;
            _renderedClass = Class;
            _renderedStyle = Style;
            _renderedText = Text;
            _renderedChildContent = ChildContent;
        }
    }
}
