using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaButton : NebulaStyledComponent
    {
        private NebulaClassCache _rootClass;
        private EventCallback<MouseEventArgs> _clickCallback;
        private NebulaVariant _renderedVariant;
        private NebulaSize _renderedSize;
        private bool _renderedDisabled;
        private bool _renderedBusy;
        private bool _renderedHasClickHandler;
        private string? _renderedClass;
        private string? _renderedStyle;
        private string? _renderedText;
        private RenderFragment? _renderedChildContent;

        [Parameter]
        public NebulaVariant Variant { get; set; }

        [Parameter]
        public NebulaSize Size { get; set; }

        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public bool Busy { get; set; }

        [Parameter]
        public EventCallback<MouseEventArgs> OnClick { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public string? Text { get; set; }

        protected override NebulaComponent Component => NebulaComponent.Button;

        private NebulaState State
        {
            get
            {
                var state = NebulaState.None;
                if (Disabled)
                {
                    state |= NebulaState.Disabled;
                }

                if (Busy)
                {
                    state |= NebulaState.Busy;
                }

                return state;
            }
        }

        private EventCallback<MouseEventArgs> ClickCallback
        {
            get
            {
                if (!OnClick.HasDelegate)
                {
                    return default;
                }

                if (!_clickCallback.HasDelegate)
                {
                    _clickCallback = EventCallback.Factory.Create<MouseEventArgs>(this, HandleClickAsync);
                }

                return _clickCallback;
            }
        }

        private string RootClasses => ResolveClass(
            ref _rootClass,
            NebulaPart.Root,
            Variant,
            Size,
            State,
            Class);

        protected override bool ShouldRender()
        {
            return AdditionalAttributesMayHaveChanged ||
                _renderedVariant != Variant ||
                _renderedSize != Size ||
                _renderedDisabled != Disabled ||
                _renderedBusy != Busy ||
                _renderedHasClickHandler != OnClick.HasDelegate ||
                !string.Equals(_renderedClass, Class, StringComparison.Ordinal) ||
                !string.Equals(_renderedStyle, Style, StringComparison.Ordinal) ||
                !string.Equals(_renderedText, Text, StringComparison.Ordinal) ||
                !ReferenceEquals(_renderedChildContent, ChildContent);
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            _renderedVariant = Variant;
            _renderedSize = Size;
            _renderedDisabled = Disabled;
            _renderedBusy = Busy;
            _renderedHasClickHandler = OnClick.HasDelegate;
            _renderedClass = Class;
            _renderedStyle = Style;
            _renderedText = Text;
            _renderedChildContent = ChildContent;
        }

        private async Task HandleClickAsync(MouseEventArgs args)
        {
            if (!Disabled && !Busy)
            {
                await OnClick.InvokeAsync(args);
            }
        }
    }
}
