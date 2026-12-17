namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>agate's <c>Boolean</c> data type (<c>agate/data_types/boolean.py</c>).</summary>
/// <param name="trueValues">The values cast to <c>True</c>, or <see langword="null"/> for <see cref="DefaultTrueValues"/>.</param>
/// <param name="falseValues">The values cast to <c>False</c>, or <see langword="null"/> for <see cref="DefaultFalseValues"/>.</param>
/// <param name="nullValues">The null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
public sealed class AgateBoolean(
    IEnumerable<string>? trueValues = null,
    IEnumerable<string>? falseValues = null,
    IEnumerable<string>? nullValues = null) : AgateDataType(nullValues)
{
    /// <summary>Gets <c>DEFAULT_TRUE_VALUES</c> (boolean.py, line 7): <c>('yes', 'y', 'true', 't', '1')</c>.</summary>
    public static IReadOnlyList<string> DefaultTrueValues { get; } = ["yes", "y", "true", "t", "1"];

    /// <summary>Gets <c>DEFAULT_FALSE_VALUES</c> (boolean.py, line 10): <c>('no', 'n', 'false', 'f', '0')</c>.</summary>
    public static IReadOnlyList<string> DefaultFalseValues { get; } = ["no", "n", "false", "f", "0"];

    /// <summary>Gets the values cast to <c>True</c>, kept as given (not lowered).</summary>
    public IReadOnlyList<string> TrueValues { get; } = [.. trueValues ?? DefaultTrueValues];

    /// <summary>Gets the values cast to <c>False</c>, kept as given (not lowered).</summary>
    public IReadOnlyList<string> FalseValues { get; } = [.. falseValues ?? DefaultFalseValues];

    /// <summary>
    /// Ports <c>Boolean.cast</c> for a string (boolean.py, lines 32-60): commas are removed and the
    /// text stripped, then its lower case is looked up in the null, true and false values in turn.
    /// </summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>A boxed <see cref="bool"/>, or <see langword="null"/> for <c>None</c>.</returns>
    /// <exception cref="AgateCastException"><c>Can not convert value %s to bool.</c></exception>
    public override object? Cast(string? value)
    {
        if (value is null)
        {
            return null;
        }

        string text = PythonStrings.Strip(value.Replace(",", string.Empty, StringComparison.Ordinal));
        string lowered = PythonStrings.Lower(text);
        if (IsNullValue(lowered))
        {
            return null;
        }

        if (TrueValues.Contains(lowered, StringComparer.Ordinal))
        {
            return true;
        }

        return FalseValues.Contains(lowered, StringComparer.Ordinal)
            ? false
            : throw new AgateCastException($"Can not convert value {text} to bool.");
    }
}
