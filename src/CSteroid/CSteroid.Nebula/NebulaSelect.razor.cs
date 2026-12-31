using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaSelect : NebulaInputBase<string?>
    {
        [Parameter]
        public string? Placeholder { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        protected override NebulaComponent Component => NebulaComponent.Select;

        private void HandleChange(ChangeEventArgs args)
        {
            CurrentValueAsString = args.Value?.ToString();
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
