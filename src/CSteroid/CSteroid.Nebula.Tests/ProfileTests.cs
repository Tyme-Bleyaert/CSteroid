using CSteroid.Nebula;
using Microsoft.Extensions.DependencyInjection;

namespace CSteroid.Nebula.Tests
{
    public sealed class ProfileTests
    {
        [Theory]
        [InlineData(
            NebulaFramework.Plain,
            "nebula-button nebula-button--primary nebula-button--small is-disabled custom")]
        [InlineData(NebulaFramework.Bootstrap, "btn btn-primary btn-sm custom")]
        [InlineData(
            NebulaFramework.Tailwind,
            "inline-flex items-center justify-center gap-2 rounded-md font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 disabled:pointer-events-none disabled:opacity-50 bg-blue-600 text-white hover:bg-blue-700 min-h-8 px-3 py-1.5 text-xs custom")]
        [InlineData(NebulaFramework.Bulma, "button is-primary is-small custom")]
        public void Button_classes_combine_semantic_state_and_custom_classes(
            NebulaFramework framework,
            string expected)
        {
            using var provider = CreateProvider(framework);
            var profile = provider.GetRequiredService<INebulaProfile>();
            var key = new NebulaClassKey(
                NebulaComponent.Button,
                NebulaPart.Root,
                NebulaVariant.Primary,
                NebulaSize.Small,
                NebulaState.Disabled);

            var actual = profile.ResolveClass(in key, " custom ");

            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData(NebulaFramework.Plain, "nebula-disclosure__content is-expanded")]
        [InlineData(NebulaFramework.Bootstrap, "card-body collapse show")]
        [InlineData(
            NebulaFramework.Tailwind,
            "border-t border-gray-200 px-4 py-3 text-gray-700")]
        [InlineData(NebulaFramework.Bulma, "card-content")]
        public void Expanded_disclosure_content_uses_the_selected_adapter(
            NebulaFramework framework,
            string expected)
        {
            using var provider = CreateProvider(framework);
            var profile = provider.GetRequiredService<INebulaProfile>();
            var key = new NebulaClassKey(
                NebulaComponent.Disclosure,
                NebulaPart.Content,
                NebulaVariant.None,
                NebulaSize.Default,
                NebulaState.Expanded);

            var actual = profile.ResolveClass(in key, null);

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Tailwind_custom_classes_override_conflicting_adapter_utilities()
        {
            using var provider = CreateProvider(NebulaFramework.Tailwind);
            var profile = provider.GetRequiredService<INebulaProfile>();
            var key = new NebulaClassKey(
                NebulaComponent.Button,
                NebulaPart.Root,
                NebulaVariant.Primary,
                NebulaSize.Default,
                NebulaState.None);

            var actual = profile.ResolveClass(in key, " px-8 text-gray-950 ");

            Assert.Equal(
                "inline-flex items-center justify-center gap-2 rounded-md font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 disabled:pointer-events-none disabled:opacity-50 bg-blue-600 hover:bg-blue-700 min-h-10 py-2 text-sm px-8 text-gray-950",
                actual);
        }

        [Theory]
        [InlineData(NebulaFramework.Plain)]
        [InlineData(NebulaFramework.Bootstrap)]
        [InlineData(NebulaFramework.Tailwind)]
        [InlineData(NebulaFramework.Bulma)]
        public void Invalid_component_part_combinations_are_rejected(NebulaFramework framework)
        {
            using var provider = CreateProvider(framework);
            var profile = provider.GetRequiredService<INebulaProfile>();
            var key = new NebulaClassKey(
                NebulaComponent.Button,
                NebulaPart.Content,
                NebulaVariant.None,
                NebulaSize.Default,
                NebulaState.None);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => profile.ResolveClass(in key, null));
        }

        private static ServiceProvider CreateProvider(NebulaFramework framework)
        {
            var services = new ServiceCollection();
            services.AddTestNebula(framework);
            return services.BuildServiceProvider();
        }
    }
}
