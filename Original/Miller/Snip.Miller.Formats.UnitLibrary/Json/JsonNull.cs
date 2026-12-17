using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// JSON's <c>null</c> as the JSON reader gives it: one shared string value <c>null</c>, which prints as <c>null</c>
/// in every text format (as mlr 6.24.0 does) and which the JSON writers recognise by reference to write unquoted.
/// </summary>
public static class JsonNull
{
    /// <summary>Gets the value the JSON reader gives for <c>null</c>.</summary>
    public static MillerValue Value { get; } = MillerValue.FromString("null");

    /// <summary>Tells whether a value is the JSON reader's <c>null</c>, not a string that happens to read <c>null</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is <see cref="Value"/> itself.</returns>
    public static bool Is(MillerValue value) => ReferenceEquals(value, Value);
}
