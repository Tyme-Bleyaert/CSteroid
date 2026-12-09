namespace CSteroid.Nebula
{
    public sealed class NebulaOptions
    {
        public NebulaCssOptions Css { get; } = new();
    }

    public sealed class NebulaCssOptions
    {
        public NebulaFramework? Framework { get; private set; }

        internal void Use(NebulaFramework framework)
        {
            Framework = framework;
        }
    }

    public static class NebulaCssOptionsExtensions
    {
        public static NebulaCssOptions UsePlain(this NebulaCssOptions css)
        {
            css.Use(NebulaFramework.Plain);
            return css;
        }

        public static NebulaCssOptions UseTailwind(this NebulaCssOptions css)
        {
            css.Use(NebulaFramework.Tailwind);
            return css;
        }

        public static NebulaCssOptions UseBootstrap(this NebulaCssOptions css)
        {
            css.Use(NebulaFramework.Bootstrap);
            return css;
        }

        public static NebulaCssOptions UseBulma(this NebulaCssOptions css)
        {
            css.Use(NebulaFramework.Bulma);
            return css;
        }
    }
}
