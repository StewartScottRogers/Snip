using System.Text;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// The text and code-point helpers Miller's string functions share: Go's <c>Mlrval.String()</c> and its
/// counting of a string in runes (Unicode code points), not UTF-16 units.
/// </summary>
internal static class MillerStringText
{
    /// <summary>Gets whether <paramref name="value"/> is a string or the empty value (Go's <c>IsStringOrVoid</c>).</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a string or the empty value.</returns>
    public static bool IsStringOrEmpty(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Empty;

    /// <summary>Gets whether <paramref name="value"/> is absent or an error (Go's <c>IsErrorOrAbsent</c>).</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for absent or error.</returns>
    public static bool IsAbsentOrError(MillerValue value) => value.Kind is MillerValueKind.Absent or MillerValueKind.Error;

    /// <summary>Gets whether <paramref name="value"/> is a map or an array.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a map or an array.</returns>
    public static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    /// <summary>
    /// Gets the text Go's <c>Mlrval.String()</c> gives: a scalar's output text, <c>(absent)</c> for absent,
    /// and <c>{}</c> or <c>[]</c> for an empty map or array. A map or array with members is written as JSON by
    /// Miller; snip does not render it here and answers <see langword="null"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text, or <see langword="null"/> for a map or array with members.</returns>
    public static string? ToText(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent => "(absent)",
        MillerValueKind.Map => value.MapValue.Count == 0 ? "{}" : null,
        MillerValueKind.Array => value.ArrayValue.Count == 0 ? "[]" : null,
        _ => value.OutputText,
    };

    /// <summary>Splits <paramref name="text"/> into its code points, as Go's <c>[]rune(s)</c> does.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The code points.</returns>
    public static Rune[] ToRunes(string text) => [.. text.EnumerateRunes()];

    /// <summary>Joins code points back into a string.</summary>
    /// <param name="runes">The code points.</param>
    /// <returns>The string.</returns>
    public static string FromRunes(ReadOnlySpan<Rune> runes)
    {
        StringBuilder builder = new();
        foreach (Rune rune in runes)
        {
            builder.Append(rune.ToString());
        }

        return builder.ToString();
    }

    /// <summary>Counts the code points in <paramref name="text"/>, as Go's <c>utf8.RuneCountInString</c> does.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of code points.</returns>
    public static int CountRunes(string text)
    {
        int count = 0;
        foreach (Rune unused in text.EnumerateRunes())
        {
            count++;
        }

        return count;
    }
}
