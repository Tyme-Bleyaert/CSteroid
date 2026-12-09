using System.Threading.Tasks;

namespace CSteroid.Nebula
{
    public sealed class NebulaModalContext
    {
        private readonly NebulaModal _owner;

        internal NebulaModalContext(NebulaModal owner)
        {
            _owner = owner;
        }

        public bool IsOpen => _owner.Open;

        public Task CloseAsync() => _owner.CloseFromTemplateAsync();
    }
}
