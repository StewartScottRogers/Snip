using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>Splits one piece of a nested value into a field, as <c>nest --explode --pairs</c> does.</summary>
internal static class NestPairs
{
    /// <summary>Splits <paramref name="piece"/> at its first pair separator.</summary>
    /// <param name="fieldName">The exploded field's name, for a piece with no pair separator.</param>
    /// <param name="piece">The piece.</param>
    /// <param name="pairSeparator">The nested pair separator.</param>
    /// <returns>The key and value, or the field's name and the whole piece.</returns>
    public static KeyValuePair<string, MillerValue> Split(string fieldName, string piece, string pairSeparator)
    {
        (string Key, string Value)? pair = GoStrings.SplitPair(piece, pairSeparator);
        return pair is { } found
            ? new(found.Key, MillerValue.FromString(found.Value))
            : new(fieldName, MillerValue.FromString(piece));
    }
}
