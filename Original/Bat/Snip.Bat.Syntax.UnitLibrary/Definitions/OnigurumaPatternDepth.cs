namespace Snip.Bat.Syntax.Definitions;

/// <summary>Measures how deep the groups and character classes of an Oniguruma pattern nest, before anything reads it that calls itself for each level.</summary>
internal static class OnigurumaPatternDepth
{
    /// <summary>Finds the deepest nesting of groups, or of classes inside a class.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The depth; 0 for a pattern with neither.</returns>
    public static int Of(string pattern)
    {
        int deepest = 0;
        int groups = 0;
        int position = 0;
        while (position < pattern.Length)
        {
            int next = OnigurumaClassSkipper.Next(pattern, position);
            groups = Math.Max(0, groups + GroupChange(pattern[position]));
            int classes = pattern[position] == '[' ? ClassDepth(pattern.AsSpan(position, next - position)) : 0;
            deepest = Math.Max(deepest, Math.Max(groups, classes));
            position = next;
        }

        return deepest;
    }

    private static int GroupChange(char character) => character switch
    {
        '(' => 1,
        ')' => -1,
        _ => 0,
    };

    private static int ClassDepth(ReadOnlySpan<char> characterClass)
    {
        int deepest = 0;
        int depth = 0;
        for (int index = 0; index < characterClass.Length; index += characterClass[index] == '\\' ? 2 : 1)
        {
            depth += characterClass[index] switch { '[' => 1, ']' => -1, _ => 0 };
            deepest = Math.Max(deepest, depth);
        }

        return deepest;
    }
}
