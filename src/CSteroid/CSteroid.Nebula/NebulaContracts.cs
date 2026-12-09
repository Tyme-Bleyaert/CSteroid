namespace CSteroid.Nebula
{
    public readonly record struct NebulaClassKey(
        NebulaComponent Component,
        NebulaPart Part,
        NebulaVariant Variant,
        NebulaSize Size,
        NebulaState State);

    public interface INebulaProfile
    {
        NebulaFramework Framework { get; }

        string StylesheetPath { get; }

        string ResolveClass(in NebulaClassKey key, string? customClass);
    }
}
