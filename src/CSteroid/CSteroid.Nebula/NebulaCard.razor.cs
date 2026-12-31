using System;
using Microsoft.AspNetCore.Components;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaCard : NebulaStyledComponent
    {
        private NebulaClassCache _rootClass;
        private NebulaClassCache _headerClass;
        private NebulaClassCache _contentClass;
        private NebulaClassCache _footerClass;
        private string? _renderedClass;
        private string? _renderedStyle;
        private string? _renderedHeaderClass;
        private string? _renderedContentClass;
        private string? _renderedFooterClass;
        private RenderFragment? _renderedHeader;
        private RenderFragment? _renderedChildContent;
        private RenderFragment? _renderedFooter;

        [Parameter]
        public string? HeaderClass { get; set; }

        [Parameter]
        public string? ContentClass { get; set; }

        [Parameter]
        public string? FooterClass { get; set; }

        [Parameter]
        public RenderFragment? Header { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public RenderFragment? Footer { get; set; }

        protected override NebulaComponent Component => NebulaComponent.Card;

        private string RootClasses => ResolvePart(ref _rootClass, NebulaPart.Root, Class);

        private string HeaderClasses => ResolvePart(ref _headerClass, NebulaPart.Header, HeaderClass);

        private string ContentClasses => ResolvePart(ref _contentClass, NebulaPart.Content, ContentClass);

        private string FooterClasses => ResolvePart(ref _footerClass, NebulaPart.Footer, FooterClass);

        protected override bool ShouldRender()
        {
            return AdditionalAttributesMayHaveChanged ||
                !string.Equals(_renderedClass, Class, StringComparison.Ordinal) ||
                !string.Equals(_renderedStyle, Style, StringComparison.Ordinal) ||
                !string.Equals(_renderedHeaderClass, HeaderClass, StringComparison.Ordinal) ||
                !string.Equals(_renderedContentClass, ContentClass, StringComparison.Ordinal) ||
                !string.Equals(_renderedFooterClass, FooterClass, StringComparison.Ordinal) ||
                !ReferenceEquals(_renderedHeader, Header) ||
                !ReferenceEquals(_renderedChildContent, ChildContent) ||
                !ReferenceEquals(_renderedFooter, Footer);
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            _renderedClass = Class;
            _renderedStyle = Style;
            _renderedHeaderClass = HeaderClass;
            _renderedContentClass = ContentClass;
            _renderedFooterClass = FooterClass;
            _renderedHeader = Header;
            _renderedChildContent = ChildContent;
            _renderedFooter = Footer;
        }

        private string ResolvePart(ref NebulaClassCache cache, NebulaPart part, string? customClass)
        {
            return ResolveClass(
                ref cache,
                part,
                NebulaVariant.None,
                NebulaSize.Default,
                NebulaState.None,
                customClass);
        }
    }
}
