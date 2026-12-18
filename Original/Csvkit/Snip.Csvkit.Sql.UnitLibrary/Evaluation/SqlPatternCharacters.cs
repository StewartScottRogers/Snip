namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>Splits text into Unicode code points, the characters LIKE and GLOB match one at a time.</summary>
internal static class SqlPatternCharacters
{
    /// <summary>The code points of <paramref name="text"/>, in order.</summary>
    internal static int[] Of(string text) => [.. text.EnumerateRunes().Select(rune => rune.Value)];
}
