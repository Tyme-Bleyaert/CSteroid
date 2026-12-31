using System;

namespace CSteroid.Nebula
{
    internal struct NebulaClassCache
    {
        private INebulaProfile? _profile;
        private NebulaClassKey _key;
        private string? _customClass;
        private string? _classes;
        private bool _hasValue;

        public string Resolve(
            INebulaProfile profile,
            in NebulaClassKey key,
            string? customClass)
        {
            if (_hasValue &&
                ReferenceEquals(_profile, profile) &&
                _key == key &&
                string.Equals(_customClass, customClass, StringComparison.Ordinal))
            {
                return _classes!;
            }

            _classes = profile.ResolveClass(in key, customClass);
            _profile = profile;
            _key = key;
            _customClass = customClass;
            _hasValue = true;
            return _classes;
        }
    }

    internal static class NebulaStateText
    {
        internal static string Format(NebulaState state)
        {
            return state switch
            {
                NebulaState.None => "none",
                NebulaState.Disabled => "disabled",
                NebulaState.Busy => "busy",
                NebulaState.Disabled | NebulaState.Busy => "disabled busy",
                NebulaState.Expanded => "expanded",
                NebulaState.Selected => "selected",
                NebulaState.Invalid => "invalid",
                NebulaState.Disabled | NebulaState.Invalid => "disabled invalid",
                NebulaState.Open => "open",
                _ => throw new ArgumentOutOfRangeException(nameof(state))
            };
        }
    }
}
