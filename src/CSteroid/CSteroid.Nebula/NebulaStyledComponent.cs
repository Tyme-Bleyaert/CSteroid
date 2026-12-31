using System.Collections.Generic;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public abstract class NebulaStyledComponent : ComponentBase
    {
        private IReadOnlyDictionary<string, object>? _renderedAdditionalAttributes;

        [Parameter(CaptureUnmatchedValues = true)]
        public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

        [Parameter]
        public string? Class { get; set; }

        [Parameter]
        public string? Style { get; set; }

        [Inject]
        protected INebulaProfile Profile { get; set; } = default!;

        protected abstract NebulaComponent Component { get; }

        private protected bool AdditionalAttributesMayHaveChanged =>
            AdditionalAttributes is not null || _renderedAdditionalAttributes is not null;

        protected override void OnAfterRender(bool firstRender)
        {
            _renderedAdditionalAttributes = AdditionalAttributes;
        }

        private protected string ResolveClass(
            ref NebulaClassCache cache,
            NebulaPart part,
            NebulaVariant variant,
            NebulaSize size,
            NebulaState state,
            string? customClass)
        {
            var key = new NebulaClassKey(Component, part, variant, size, state);
            return cache.Resolve(Profile, in key, customClass);
        }
    }
}
