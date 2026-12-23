namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// A value's text as the built-in functions use it: Miller's <c>Mlrval.String()</c>, which is <c>(absent)</c> for absent
/// and otherwise what <see cref="MillerValueString"/> gives, however deeply the value nests.
/// </summary>
internal static class MillerValueText
{
    private const string AbsentText = "(absent)";

    /// <summary>Gives a value's text: a scalar as it prints, and a map or an array as Miller's multi-line JSON.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    /// <exception cref="MillerTextTooLongException">The text is longer than a .NET string can be.</exception>
    public static string Format(MillerValue value) => value.Kind == MillerValueKind.Absent ? AbsentText : MillerValueString.Of(value);

    /// <summary>Gives a text to order values by, whose length stays in line with the value's size where that of <see cref="Format"/> does not.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string ToSortKey(MillerValue value) => value.Kind == MillerValueKind.Absent ? AbsentText : MillerValueString.KeyOf(value);
}
