using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public abstract class NebulaBooleanInput : NebulaInputBase<bool>
    {
        protected void HandleChange(ChangeEventArgs args)
        {
            CurrentValueAsString = args.Value?.ToString();
        }

        protected override bool TryParseValueFromString(
            string? value,
            out bool result,
            [NotNullWhen(false)] out string? validationErrorMessage)
        {
            var success = bool.TryParse(value, out result);
            validationErrorMessage = success ? null : "The " + Label + " field is not valid.";
            return success;
        }
    }
}
