namespace Snip.Bat.Syntax.Definitions;

/// <summary>Finds where a character class of an Oniguruma pattern ends, nested classes included, as syntect's
/// <c>parse_character_class</c> (src/parsing/yaml_load.rs) does.</summary>
internal static class OnigurumaClassSkipper
{
    /// <summary>Returns the index just past the class.</summary>
    /// <param name="pattern">The whole pattern.</param>
    /// <param name="start">The index of the class's opening bracket.</param>
    /// <returns>The index past the closing bracket, or the pattern's length when the class is not closed.</returns>
    public static int EndOf(string pattern, int start)
    {
        int position = SkipFirstLiteral(pattern, start + 1);
        int depth = 1;
        while (position < pattern.Length && depth > 0)
        {
            depth += pattern[position] switch { '[' => 1, ']' => -1, _ => 0 };
            position += pattern[position] == '\\' ? 2 : 1;
        }

        return Math.Min(position, pattern.Length);
    }

    /// <summary>Returns the index of what follows one piece of a pattern: a whole class, an escape, or one character.</summary>
    /// <param name="pattern">The whole pattern.</param>
    /// <param name="position">The index of the piece.</param>
    /// <returns>The index past it, which may pass the end of the pattern after a lone backslash.</returns>
    public static int Next(string pattern, int position) => pattern[position] switch
    {
        '\\' => position + 2,
        '[' => EndOf(pattern, position),
        _ => position + 1,
    };

    // A ']' straight after '[' or '[^' is a literal.
    private static int SkipFirstLiteral(string pattern, int position)
    {
        int afterCaret = position + (HasAt(pattern, position, '^') ? 1 : 0);
        return afterCaret + (HasAt(pattern, afterCaret, ']') ? 1 : 0);
    }

    private static bool HasAt(string pattern, int position, char expected) => position < pattern.Length && pattern[position] == expected;
}
