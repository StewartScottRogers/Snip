namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// What a <see cref="PythonDecimal"/> holds, as <c>_pydecimal.Decimal</c> tells it apart by its
/// <c>_is_special</c> flag and its <c>_exp</c> (<c>'F'</c>, <c>'n'</c> or <c>'N'</c>).
/// </summary>
public enum PythonDecimalKind
{
    /// <summary>A finite number: a coefficient and an exponent.</summary>
    Finite,

    /// <summary>An infinity (<c>_exp == 'F'</c>).</summary>
    Infinity,

    /// <summary>A quiet NaN (<c>_exp == 'n'</c>).</summary>
    QuietNaN,

    /// <summary>A signalling NaN (<c>_exp == 'N'</c>).</summary>
    SignalingNaN,
}
