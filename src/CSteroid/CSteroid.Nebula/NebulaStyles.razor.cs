using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaStyles : ComponentBase
    {
        [Inject]
        private INebulaProfile Profile { get; set; } = default!;

        private string Href =>
#if NET10_0
            Assets[Profile.StylesheetPath];
#else
            Profile.StylesheetPath;
#endif

        protected override bool ShouldRender() => false;
    }
}
