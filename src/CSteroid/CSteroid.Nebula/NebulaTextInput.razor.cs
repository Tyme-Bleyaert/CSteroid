using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaTextInput : NebulaInputBase<string?>
    {
        [Parameter]
        public string? Placeholder { get; set; }

        protected override NebulaComponent Component => NebulaComponent.TextInput;

        protected override bool TryParseValueFromString(
            string? value,
            out string? result,
            [NotNullWhen(false)] out string? validationErrorMessage)
        {
            result = value;
            validationErrorMessage = null;
            return true;
        }

        private void HandleInput(ChangeEventArgs args)
        {
            CurrentValueAsString = args.Value?.ToString();
        }
    }
}
