using System.Threading.Tasks;

namespace CSteroid.Nebula
{
    public sealed class NebulaDisclosureContext
    {
        private readonly NebulaDisclosure _owner;

        internal NebulaDisclosureContext(NebulaDisclosure owner)
        {
            _owner = owner;
        }

        public bool IsOpen => _owner.Open;

        public Task CloseAsync() => _owner.CloseFromTemplateAsync();
    }
}
