using CSteroid.Nebula;
using Nebula.Gallery.Profiles;

namespace Nebula.Gallery
{
    internal sealed class GalleryFrameworkState
    {
        private static readonly GalleryFramework[] SupportedFrameworks =
        {
            new("plain", "Plain", null, new PlainNebulaProfile()),
            new("bootstrap", "Bootstrap 5", "bootstrap/bootstrap.min.css", new Bootstrap5NebulaProfile()),
            new("tailwind", "Tailwind 4", null, new Tailwind4NebulaProfile()),
            new("bulma", "Bulma 1", "bulma/bulma.min.css", new Bulma1NebulaProfile())
        };

        private GalleryFramework _selected = SupportedFrameworks[0];

        public IReadOnlyList<GalleryFramework> Frameworks => SupportedFrameworks;

        public GalleryFramework Selected => _selected;

        public event Action? Changed;

        public void Select(string id)
        {
            var next = Array.Find(
                SupportedFrameworks,
                framework => string.Equals(framework.Id, id, StringComparison.Ordinal));
            if (next is null)
            {
                throw new ArgumentException("Unknown gallery CSS framework.", nameof(id));
            }

            if (ReferenceEquals(_selected, next))
            {
                return;
            }

            _selected = next;
            Changed?.Invoke();
        }
    }

    internal sealed record GalleryFramework(
        string Id,
        string DisplayName,
        string? FrameworkStylesheet,
        INebulaProfile Profile);
}
