using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// JSON's <c>null</c> as the JSON reader gives it: <see cref="MillerValue.Null"/>, which prints as <c>null</c> in
/// every text format (as mlr 6.24.0 does) and which the JSON writers write unquoted.
/// </summary>
public static class JsonNull
{
    /// <summary>Gets the value the JSON reader gives for <c>null</c>.</summary>
    public static MillerValue Value => MillerValue.Null;

    /// <summary>Tells whether a value is of the null kind, not a string that happens to read <c>null</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is of <see cref="MillerValueKind.Null"/>.</returns>
    public static bool Is(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Kind == MillerValueKind.Null;
    }
}
