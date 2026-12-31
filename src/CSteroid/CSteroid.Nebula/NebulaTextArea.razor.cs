using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaTextArea : NebulaInputBase<string?>
    {
        [Parameter]
        public string? Placeholder { get; set; }

        [Parameter]
        public int Rows { get; set; } = 3;

        protected override NebulaComponent Component => NebulaComponent.TextArea;

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (Rows <= 0)
            {
                throw new InvalidOperationException("NebulaTextArea requires Rows to be greater than zero.");
            }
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
