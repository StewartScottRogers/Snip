namespace Snip.RustRegex.Structure;

/// <summary>The sets behind the classes in brackets, such as <c>[:alpha:]</c>.</summary>
internal static class AsciiClasses
{
    private static readonly Dictionary<string, CharacterSet> Sets = new(StringComparer.Ordinal)
    {
        ["alnum"] = CharacterSet.Of(('0', '9'), ('A', 'Z'), ('a', 'z')),
        ["alpha"] = CharacterSet.Of(('A', 'Z'), ('a', 'z')),
        ["ascii"] = CharacterSet.Of((0, 0x7F)),
        ["blank"] = CharacterSet.Of(('\t', '\t'), (' ', ' ')),
        ["cntrl"] = CharacterSet.Of((0, 0x1F), (0x7F, 0x7F)),
        ["digit"] = CharacterSet.Of(('0', '9')),
        ["graph"] = CharacterSet.Of(('!', '~')),
        ["lower"] = CharacterSet.Of(('a', 'z')),
        ["print"] = CharacterSet.Of((' ', '~')),
        ["punct"] = CharacterSet.Of(('!', '/'), (':', '@'), ('[', '`'), ('{', '~')),
        ["space"] = CharacterSet.Of(('\t', '\r'), (' ', ' ')),
        ["upper"] = CharacterSet.Of(('A', 'Z')),
        ["word"] = CharacterSet.Of(('0', '9'), ('A', 'Z'), ('_', '_'), ('a', 'z')),
        ["xdigit"] = CharacterSet.Of(('0', '9'), ('A', 'F'), ('a', 'f')),
    };

    /// <summary>The set of a name such as <c>alpha</c>; null when the regex crate does not know it.</summary>
    /// <param name="name">The name.</param>
    public static CharacterSet? Find(string name) => Sets.GetValueOrDefault(name);
}
