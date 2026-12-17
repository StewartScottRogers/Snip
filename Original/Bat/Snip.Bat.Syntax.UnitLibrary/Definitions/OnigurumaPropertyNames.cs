namespace Snip.Bat.Syntax.Definitions;

/// <summary>The character class each Oniguruma property name (<c>\p{Alpha}</c>) and POSIX bracket
/// (<c>[:alpha:]</c>) stands for, written as .NET character class content.</summary>
internal static class OnigurumaPropertyNames
{
    private static readonly Dictionary<string, (string Content, string? Negated)> Classes = new()
    {
        ["alpha"] = (@"\p{L}\p{M}", null),
        ["alnum"] = (@"\p{L}\p{M}\p{Nd}", null),
        ["digit"] = (@"\p{Nd}", @"\P{Nd}"),
        ["upper"] = (@"\p{Lu}", @"\P{Lu}"),
        ["lower"] = (@"\p{Ll}", @"\P{Ll}"),
        ["space"] = (@"\s", @"\S"),
        ["blank"] = (@"\p{Zs}\t", null),
        ["punct"] = (@"\p{P}", @"\P{P}"),
        ["cntrl"] = (@"\p{Cc}", @"\P{Cc}"),
        ["xdigit"] = ("0-9a-fA-F", null),
        ["word"] = (@"\w", @"\W"),
        ["ascii"] = (@"\x00-\x7F", null),
    };

    /// <summary>The class content for a property name, as it goes inside <c>[...]</c>.</summary>
    /// <param name="name">The name as written; case, spaces, hyphens and underscores are ignored as Oniguruma ignores them.</param>
    /// <returns>The content, or <c>\p{name}</c> unchanged for a name .NET reads itself, such as a general category.</returns>
    public static string Content(string name)
        => Classes.TryGetValue(Normalize(name), out (string Content, string? Negated) found) ? found.Content : $@"\p{{{name}}}";

    /// <summary>The negated class content for a property name, usable inside a wider <c>[...]</c>.</summary>
    /// <param name="name">The name as written.</param>
    /// <returns>The negated content, or <see langword="null"/> when .NET has no single escape for it.</returns>
    public static string? NegatedContent(string name)
        => Classes.TryGetValue(Normalize(name), out (string Content, string? Negated) found) ? found.Negated : $@"\P{{{name}}}";

    private static string Normalize(string name)
        => name.Replace(" ", "", StringComparison.Ordinal)
            .Replace("_", "", StringComparison.Ordinal)
            .Replace("-", "", StringComparison.Ordinal)
            .ToLowerInvariant();
}
