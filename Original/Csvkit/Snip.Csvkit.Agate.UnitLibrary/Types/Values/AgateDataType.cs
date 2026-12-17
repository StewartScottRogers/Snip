namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// agate's <c>DataType</c> (<c>agate/data_types/base.py</c>): the null values a type casts to
/// <c>None</c>, and <c>test</c>, which tells type inference whether a value casts.
/// </summary>
public abstract class AgateDataType
{
    /// <summary>Ports <c>DataType.__init__</c>: keeps the null values lowered (<c>v.lower()</c>).</summary>
    /// <param name="nullValues">The null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
    protected AgateDataType(IEnumerable<string>? nullValues)
    {
        NullValues = [.. (nullValues ?? AgateNullValues.Default).Select(PythonStrings.Lower)];
    }

    /// <summary>Gets the lowered null values (<c>self.null_values</c>).</summary>
    public IReadOnlyList<string> NullValues { get; }

    /// <summary>Ports <c>DataType.test</c>: whether <see cref="Cast"/> takes the value without a <c>CastError</c>.</summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns><see langword="true"/> when the value casts.</returns>
    public bool Test(string? value)
    {
        try
        {
            Cast(value);
        }
        catch (AgateCastException)
        {
            return false;
        }

        return true;
    }

    /// <summary>Coerces a value read from a table into this type (<c>DataType.cast</c>).</summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The cast value, or <see langword="null"/> for <c>None</c>.</returns>
    /// <exception cref="AgateCastException">The value cannot be cast.</exception>
    public abstract object? Cast(string? value);

    /// <summary>Tells whether a lowered value is one of <see cref="NullValues"/> (<c>in self.null_values</c>).</summary>
    /// <param name="lowered">The lowered value.</param>
    /// <returns><see langword="true"/> when it casts to <c>None</c>.</returns>
    protected bool IsNullValue(string lowered) => NullValues.Contains(lowered, StringComparer.Ordinal);
}
