using System;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed class NebulaTabItem
    {
        public NebulaTabItem(string title, RenderFragment content)
        {
            Title = !string.IsNullOrWhiteSpace(title)
                ? title
                : throw new ArgumentException("A tab requires a title.", nameof(title));
            Content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Title { get; }

        public RenderFragment Content { get; }

        public bool Disabled { get; init; }
    }
}
