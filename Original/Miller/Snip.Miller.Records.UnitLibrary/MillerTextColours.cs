namespace Snip.Miller.Records;

/// <summary>
/// The terminal escapes a run writes before and after each name and value, as mlr 6.24.0's <c>pkg/colorizer</c> does. They hold only
/// what a known colour name or code gives, never text from the user or the data.
/// </summary>
/// <param name="NameStart">What comes before a field name, or a key of a map; empty for the colour <c>plain</c>.</param>
/// <param name="ValueStart">What comes before a value; empty for the colour <c>plain</c>.</param>
public sealed record MillerTextColours(string NameStart, string ValueStart)
{
    /// <summary>What comes after every coloured text, <c>plain</c> ones too.</summary>
    public const string Reset = "\u001b[0m";

    /// <summary>Colours a name.</summary>
    /// <param name="text">The name as it is written without colour.</param>
    /// <returns>The coloured name.</returns>
    public string Name(string text) => this.NameStart + text + Reset;

    /// <summary>Colours a value.</summary>
    /// <param name="text">The value as it is written without colour.</param>
    /// <returns>The coloured value.</returns>
    public string Value(string text) => this.ValueStart + text + Reset;
}
