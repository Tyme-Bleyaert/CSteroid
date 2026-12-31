using System;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaSpinner : NebulaStyledComponent
    {
        private NebulaClassCache _rootClass;
        private NebulaVariant _renderedVariant;
        private NebulaSize _renderedSize;
        private string? _renderedLabel;
        private string? _renderedClass;
        private string? _renderedStyle;

        [Parameter]
        public NebulaVariant Variant { get; set; }

        [Parameter]
        public NebulaSize Size { get; set; }

        [Parameter]
        public string Label { get; set; } = "Loading";

        protected override NebulaComponent Component => NebulaComponent.Spinner;

        private string RootClasses => ResolveClass(
            ref _rootClass,
            NebulaPart.Root,
            Variant,
            Size,
            NebulaState.Busy,
            Class);

        protected override void OnParametersSet()
        {
            if (string.IsNullOrWhiteSpace(Label))
            {
                throw new InvalidOperationException("NebulaSpinner requires an accessible Label.");
            }
        }

        protected override bool ShouldRender()
        {
            return AdditionalAttributesMayHaveChanged ||
                _renderedVariant != Variant ||
                _renderedSize != Size ||
                !string.Equals(_renderedLabel, Label, StringComparison.Ordinal) ||
                !string.Equals(_renderedClass, Class, StringComparison.Ordinal) ||
                !string.Equals(_renderedStyle, Style, StringComparison.Ordinal);
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            _renderedVariant = Variant;
            _renderedSize = Size;
            _renderedLabel = Label;
            _renderedClass = Class;
            _renderedStyle = Style;
        }
    }
}
