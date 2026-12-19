namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Oniguruma's character property names (<c>\p{Lu}</c>, <c>\p{^Alpha}</c>) and POSIX bracket names
/// (<c>[:alpha:]</c>) as .NET class text. Names are matched as Oniguruma matches them: case, spaces, underscores and
/// hyphens ignored. The POSIX-like names are approximated by Unicode general categories; script names
/// (<c>\p{Greek}</c>) have no .NET counterpart and are refused (ADR-0147).
/// </summary>
internal static class JqPatternProperties
{
    private static readonly Dictionary<string, string> Categories = "L Lu Ll Lt Lm Lo M Mn Mc Me N Nd Nl No P Pc Pd Ps Pe Pi Pf Po S Sm Sc Sk So Z Zs Zl Zp C Cc Cf Cs Co Cn"
        .Split(' ')
        .ToDictionary(category => category.ToLowerInvariant(), StringComparer.Ordinal);

    private static readonly Dictionary<string, string> PosixSets = new(StringComparer.Ordinal)
    {
        ["alnum"] = @"\p{L}\p{Nl}\p{Nd}",
        ["alpha"] = @"\p{L}\p{Nl}",
        ["ascii"] = @"\u0000-\u007F",
        ["blank"] = @"\t\p{Zs}",
        ["cntrl"] = @"\p{Cc}",
        ["digit"] = @"\p{Nd}",
        ["graph"] = @"\p{L}\p{M}\p{N}\p{P}\p{S}",
        ["lower"] = @"\p{Ll}",
        ["print"] = @"\p{L}\p{M}\p{N}\p{P}\p{S}\p{Zs}",
        ["punct"] = @"\p{P}$+<=>\^`|~",
        ["space"] = @"\s",
        ["upper"] = @"\p{Lu}",
        ["xdigit"] = @"0-9A-Fa-f",
        ["word"] = @"\w",
    };

    /// <summary>Gets the class text of a POSIX bracket name, as <c>alpha</c>.</summary>
    /// <param name="name">The name between <c>[:</c> and <c>:]</c>, without a <c>^</c>.</param>
    /// <returns>The text to put inside a .NET class.</returns>
    public static string PosixBracket(string name)
    {
        return PosixSets.TryGetValue(name, out string? set) ? set : throw JqRegexFailure.Of("invalid POSIX bracket type");
    }

    /// <summary>Gets the .NET text of <c>\p{NAME}</c> or <c>\P{NAME}</c> outside a class.</summary>
    /// <param name="name">The text between the braces, with any leading <c>^</c>.</param>
    /// <param name="negated">Whether the escape was <c>\P</c>.</param>
    /// <returns>The .NET text.</returns>
    public static string Outside(string name, bool negated)
    {
        (string key, bool not) = Key(name, negated);
        if (Categories.TryGetValue(key, out string? category))
        {
            return $@"\{(not ? 'P' : 'p')}{{{category}}}";
        }

        return $"[{(not ? "^" : string.Empty)}{Set(key, name)}]";
    }

    /// <summary>Gets the .NET text of <c>\p{NAME}</c> or <c>\P{NAME}</c> inside a class.</summary>
    /// <param name="name">The text between the braces, with any leading <c>^</c>.</param>
    /// <param name="negated">Whether the escape was <c>\P</c>.</param>
    /// <returns>The .NET text.</returns>
    public static string Inside(string name, bool negated)
    {
        (string key, bool not) = Key(name, negated);
        if (Categories.TryGetValue(key, out string? category))
        {
            return $@"\{(not ? 'P' : 'p')}{{{category}}}";
        }

        return not ? throw JqRegexFailure.Of($"snip cannot negate \\p{{{name}}} inside a character class") : Set(key, name);
    }

    private static (string Key, bool Negated) Key(string name, bool negated)
    {
        bool caret = name.StartsWith('^');
        string key = string.Concat((caret ? name[1..] : name).Where(character => character is not (' ' or '_' or '-')));
        return (key.ToLowerInvariant(), negated ^ caret);
    }

    private static string Set(string key, string name)
    {
        return key == "any" ? @"\s\S"
            : PosixSets.TryGetValue(key, out string? set) ? set
            : throw JqRegexFailure.Of($"invalid character property name {{{name}}}");
    }
}
