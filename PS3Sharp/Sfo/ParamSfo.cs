using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace PS3Sharp.Sfo
{
    internal sealed class ParamSfo
    {
        private readonly ImmutableDictionary<string, uint> _uintDictionary;
        private readonly ImmutableDictionary<string, string> _stringsDictionary;

        internal string TitleID => _stringsDictionary["TITLE_ID"];
        internal string Title => _stringsDictionary["TITLE"];

        internal bool TryGetUInt(string key, out uint value) => _uintDictionary.TryGetValue(key, out value);
        internal bool TryGetString(string key, [NotNullWhen(true)] out string? value) => _stringsDictionary.TryGetValue(key, out value);

        internal ParamSfo(Dictionary<string, uint> uints, Dictionary<string, string> strings)
        {
            _uintDictionary = uints.ToImmutableDictionary();
            _stringsDictionary = strings.ToImmutableDictionary();
        }
    }
}
