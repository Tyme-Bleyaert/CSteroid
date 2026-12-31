using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaRadio : NebulaInputBase<string?>
    {
        [Parameter, EditorRequired]
        public string Name { get; set; } = string.Empty;

        [Parameter, EditorRequired]
        public string Option { get; set; } = string.Empty;

        protected override NebulaComponent Component => NebulaComponent.Radio;

        private bool IsChecked => string.Equals(CurrentValue, Option, StringComparison.Ordinal);

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new InvalidOperationException("NebulaRadio requires a group Name.");
            }

            if (string.IsNullOrWhiteSpace(Option))
            {
                throw new InvalidOperationException("NebulaRadio requires an Option value.");
            }
        }

        private void HandleChange()
        {
            CurrentValue = Option;
        }

        protected override bool TryParseValueFromString(
            string? value,
            out string? result,
            [NotNullWhen(false)] out string? validationErrorMessage)
        {
            result = value;
            validationErrorMessage = null;
            return true;
        }
    }
}
