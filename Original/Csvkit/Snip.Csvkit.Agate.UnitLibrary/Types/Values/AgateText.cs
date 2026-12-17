namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>agate's <c>Text</c> data type (<c>agate/data_types/text.py</c>).</summary>
/// <param name="castNulls">Whether a null value casts to <c>None</c> (<c>cast_nulls</c>, default <see langword="true"/>).</param>
/// <param name="nullValues">The null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
public sealed class AgateText(bool castNulls = true, IEnumerable<string>? nullValues = null) : AgateDataType(nullValues)
{
    /// <summary>Gets a value indicating whether a null value casts to <c>None</c> (<c>cast_nulls</c>).</summary>
    public bool CastNulls { get; } = castNulls;

    /// <summary>
    /// Ports <c>Text.cast</c> (text.py, lines 17-32): with <see cref="CastNulls"/>, a value whose
    /// stripped, lowered text is a null value is <c>None</c>; any other value is kept as it is.
    /// </summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The text, or <see langword="null"/> for <c>None</c>.</returns>
    public override object? Cast(string? value)
    {
        if (value is null || (CastNulls && IsNullValue(PythonStrings.Lower(PythonStrings.Strip(value)))))
        {
            return null;
        }

        return value;
    }
}
