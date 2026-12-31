using System;
using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaProgress : NebulaStyledComponent
    {
        private NebulaClassCache _rootClass;
        private NebulaClassCache _indicatorClass;
        private NebulaVariant _renderedVariant;
        private NebulaSize _renderedSize;
        private int _renderedValue;
        private int _renderedMax;
        private bool _renderedIndeterminate;
        private string? _renderedLabel;
        private string? _renderedIndicatorClass;
        private string? _renderedClass;
        private string? _renderedStyle;

        [Parameter]
        public NebulaVariant Variant { get; set; }

        [Parameter]
        public NebulaSize Size { get; set; }

        [Parameter]
        public int Value { get; set; }

        [Parameter]
        public int Max { get; set; } = 100;

        [Parameter]
        public bool Indeterminate { get; set; }

        [Parameter]
        public string Label { get; set; } = "Progress";

        [Parameter]
        public string? IndicatorClass { get; set; }

        protected override NebulaComponent Component => NebulaComponent.Progress;

        private NebulaState State => Indeterminate ? NebulaState.Busy : NebulaState.None;

        private int NormalizedValue => Math.Min(Math.Max(Value, 0), Max);

        private string MaximumText => Max.ToString(CultureInfo.InvariantCulture);

        private string? AriaValueNow => Indeterminate
            ? null
            : NormalizedValue.ToString(CultureInfo.InvariantCulture);

        private string? IndicatorStyle
        {
            get
            {
                if (Indeterminate)
                {
                    return null;
                }

                var percentage = (double)NormalizedValue * 100 / Max;
                return "width: " + percentage.ToString("0.###", CultureInfo.InvariantCulture) + "%";
            }
        }

        private string RootClasses => ResolveClass(
            ref _rootClass,
            NebulaPart.Root,
            NebulaVariant.None,
            Size,
            State,
            Class);

        private string IndicatorClasses => ResolveClass(
            ref _indicatorClass,
            NebulaPart.Indicator,
            Variant,
            NebulaSize.Default,
            State,
            IndicatorClass);

        protected override void OnParametersSet()
        {
            if (string.IsNullOrWhiteSpace(Label))
            {
                throw new InvalidOperationException("NebulaProgress requires an accessible Label.");
            }

            if (Max <= 0)
            {
                throw new InvalidOperationException("NebulaProgress requires Max to be greater than zero.");
            }
        }

        protected override bool ShouldRender()
        {
            return AdditionalAttributesMayHaveChanged ||
                _renderedVariant != Variant ||
                _renderedSize != Size ||
                _renderedValue != Value ||
                _renderedMax != Max ||
                _renderedIndeterminate != Indeterminate ||
                !string.Equals(_renderedLabel, Label, StringComparison.Ordinal) ||
                !string.Equals(_renderedIndicatorClass, IndicatorClass, StringComparison.Ordinal) ||
                !string.Equals(_renderedClass, Class, StringComparison.Ordinal) ||
                !string.Equals(_renderedStyle, Style, StringComparison.Ordinal);
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            _renderedVariant = Variant;
            _renderedSize = Size;
            _renderedValue = Value;
            _renderedMax = Max;
            _renderedIndeterminate = Indeterminate;
            _renderedLabel = Label;
            _renderedIndicatorClass = IndicatorClass;
            _renderedClass = Class;
            _renderedStyle = Style;
        }
    }
}
