using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What the names of <see cref="UnicodePropertyData"/> name.</summary>
internal enum UnicodePropertyKind
{
    /// <summary>The characters of a script.</summary>
    Script,

    /// <summary>The characters that a script uses, those it shares with others too.</summary>
    ScriptExtensions,

    /// <summary>A bidirectional class.</summary>
    BidiClass,

    /// <summary>A property that a character has or has not.</summary>
    Binary,
}

/// <summary>
/// The properties of Unicode 16.0.0 that PCRE2 10.45 takes after <c>\p</c> beside the general categories: scripts, bidirectional classes and
/// binary properties. The name of a script means its script extensions, but for Common and Inherited, as was measured with rg 16.0.0 (ADR-0034).
/// </summary>
internal static class UnicodeProperties
{
    // What can stand before a colon or an equals sign.
    private static readonly Dictionary<string, UnicodePropertyKind> Prefixes = new(StringComparer.Ordinal)
    {
        ["sc"] = UnicodePropertyKind.Script,
        ["script"] = UnicodePropertyKind.Script,
        ["scx"] = UnicodePropertyKind.ScriptExtensions,
        ["scriptextensions"] = UnicodePropertyKind.ScriptExtensions,
        ["bc"] = UnicodePropertyKind.BidiClass,
        ["bidiclass"] = UnicodePropertyKind.BidiClass,
    };

    // The scripts whose names alone mean the script.
    private static readonly string[] SharedScripts = ["common", "zyyy", "inherited", "zinh", "qaai"];

    private static readonly Dictionary<(UnicodePropertyKind Kind, string Name), int> Indexes = UnicodePropertyData.Sets
        .SelectMany((set, index) => set.Names.Split(' ').Select(name => (Key: (set.Kind, name), Index: index)))
        .ToDictionary(named => named.Key, named => named.Index);

    // Each class is made once, however often a pattern names it: a pattern can name one many thousand times.
    private static readonly Lazy<CharacterClass>[] Classes =
        [.. UnicodePropertyData.Sets.Select(set => new Lazy<CharacterClass>(() => CharacterClass.OfNamed(SetOf(set.Start, set.Count))))];

    /// <summary>The characters that have a property.</summary>
    /// <param name="name">Its name in lowercase, without spaces, hyphens and underscores, with what stands before a colon or an equals sign.</param>
    /// <returns>The class; null when there is no property of that name.</returns>
    public static CharacterClass? Find(string name)
    {
        int separator = name.AsSpan().IndexOfAny(':', '=');
        if (separator < 0)
        {
            return Find(ScriptKind(UnicodePropertyKind.ScriptExtensions, name), name) ?? Find(UnicodePropertyKind.Binary, name);
        }

        if (!Prefixes.TryGetValue(name[..separator], out UnicodePropertyKind kind))
        {
            return null;
        }

        string value = name[(separator + 1)..];

        // PCRE2 finds Bidi_Control and Bidi_Mirrored after the prefix of a bidirectional class too, as bc:c, bc:control and bc:m.
        return kind == UnicodePropertyKind.BidiClass
            ? Find(kind, value) ?? Find(UnicodePropertyKind.Binary, "bidi" + value)
            : Find(ScriptKind(kind, value), value);
    }

    // What Common and Inherited share with other scripts is theirs, whatever stands before their names.
    private static UnicodePropertyKind ScriptKind(UnicodePropertyKind kind, string name) => SharedScripts.Contains(name) ? UnicodePropertyKind.Script : kind;

    private static CharacterClass? Find(UnicodePropertyKind kind, string name) => Indexes.TryGetValue((kind, name), out int index) ? Classes[index].Value : null;

    private static CharacterSet SetOf(int start, int count)
    {
        ReadOnlySpan<int> bounds = UnicodePropertyData.Bounds.Slice(start, count);
        (int First, int Last)[] ranges = new (int, int)[count / 2];
        for (int index = 0; index < ranges.Length; index++)
        {
            ranges[index] = (bounds[2 * index], bounds[(2 * index) + 1]);
        }

        return CharacterSet.Of(ranges);
    }
}
