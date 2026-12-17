using System.Numerics;

namespace Snip.Csvkit.Agate.Types.TimeParse;

/// <summary>
/// The seconds pytimeparse 1.1.10's <c>timeparse</c> returns when it parses a time expression: a Python
/// <c>int</c> (<see cref="Integer"/>) or a Python <c>float</c> (<see cref="Float"/>), as its docstring
/// promises ("If possible, the return value will be an <c>int</c>; if this is not possible, the return will
/// be a <c>float</c>").
/// </summary>
public sealed class PyTimeParseSeconds
{
    private PyTimeParseSeconds(bool isInteger, BigInteger integer, double @float)
    {
        IsInteger = isInteger;
        Integer = integer;
        Float = @float;
    }

    /// <summary>Gets a value indicating whether the seconds are a Python <c>int</c>.</summary>
    public bool IsInteger { get; }

    /// <summary>Gets the seconds when they are a Python <c>int</c>; zero otherwise.</summary>
    public BigInteger Integer { get; }

    /// <summary>Gets the seconds when they are a Python <c>float</c>; zero otherwise.</summary>
    public double Float { get; }

    /// <summary>Creates seconds that are a Python <c>int</c>.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <returns>The seconds as an <c>int</c>.</returns>
    public static PyTimeParseSeconds FromInteger(BigInteger seconds) => new(true, seconds, 0.0);

    /// <summary>Creates seconds that are a Python <c>float</c>.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <returns>The seconds as a <c>float</c>.</returns>
    public static PyTimeParseSeconds FromFloat(double seconds) => new(false, BigInteger.Zero, seconds);
}
