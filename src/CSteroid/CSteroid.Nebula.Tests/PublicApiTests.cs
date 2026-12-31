namespace CSteroid.Nebula.Tests
{
    public sealed class PublicApiTests
    {
        [Fact]
        public void Exported_types_match_the_reviewed_v1_surface()
        {
            var expected = new[]
            {
                "CSteroid.Nebula.INebulaProfile",
                "CSteroid.Nebula.NebulaAlert",
                "CSteroid.Nebula.NebulaBadge",
                "CSteroid.Nebula.NebulaBooleanInput",
                "CSteroid.Nebula.NebulaButton",
                "CSteroid.Nebula.NebulaCard",
                "CSteroid.Nebula.NebulaCheckbox",
                "CSteroid.Nebula.NebulaClassKey",
                "CSteroid.Nebula.NebulaComponent",
                "CSteroid.Nebula.NebulaCssOptions",
                "CSteroid.Nebula.NebulaCssOptionsExtensions",
                "CSteroid.Nebula.NebulaDisclosure",
                "CSteroid.Nebula.NebulaDisclosureContext",
                "CSteroid.Nebula.NebulaFramework",
                "CSteroid.Nebula.NebulaInputBase`1",
                "CSteroid.Nebula.NebulaModal",
                "CSteroid.Nebula.NebulaModalContext",
                "CSteroid.Nebula.NebulaNavigationLink",
                "CSteroid.Nebula.NebulaOptions",
                "CSteroid.Nebula.NebulaPart",
                "CSteroid.Nebula.NebulaProgress",
                "CSteroid.Nebula.NebulaRadio",
                "CSteroid.Nebula.NebulaSelect",
                "CSteroid.Nebula.NebulaSize",
                "CSteroid.Nebula.NebulaSpinner",
                "CSteroid.Nebula.NebulaState",
                "CSteroid.Nebula.NebulaStyledComponent",
                "CSteroid.Nebula.NebulaStyles",
                "CSteroid.Nebula.NebulaSwitch",
                "CSteroid.Nebula.NebulaTabItem",
                "CSteroid.Nebula.NebulaTabs",
                "CSteroid.Nebula.NebulaTextArea",
                "CSteroid.Nebula.NebulaTextInput",
                "CSteroid.Nebula.NebulaTooltip",
                "CSteroid.Nebula.NebulaVariant",
                // Razor emits this import holder as public. It is not a supported consumer contract.
                "CSteroid.Nebula._Imports"
            };
            var actual = Array.ConvertAll(
                typeof(NebulaButton).Assembly.GetExportedTypes(),
                type => type.FullName!);
            Array.Sort(actual, StringComparer.Ordinal);

            Assert.Equal(expected, actual);
        }
    }
}
