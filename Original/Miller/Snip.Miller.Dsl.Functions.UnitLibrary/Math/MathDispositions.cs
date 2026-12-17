using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// The disposition tables of Miller 6.24.0's math functions, transcribed from <c>pkg/bifs/mathlib.go</c> and
/// <c>arithmetic.go</c> with the bytes, funct and null rows and columns left out. Rows and columns run int,
/// float, boolean, empty, string, array, map, error, absent.
/// </summary>
internal static class MathDispositions
{
    /// <summary>Gets Miller's <c>mudispo</c> and <c>imudispo</c>: empty stays empty, collections and absent give absent.</summary>
    public static UnaryDispositionTable Unary { get; } = new("cctvtaata");

    /// <summary>Gets the table of <c>atan2</c>: as <c>**</c>'s, except absent before a boolean is a type error.</summary>
    public static BinaryDispositionTable Atan2 { get; } = new(
        "cctvtttt1", "cctvtttt1", "tttttttta", "vvtvtttta", "tttttttta", "tttttttta", "tttttttta", "tttttttta", "iftaaaaaa");

    /// <summary>Gets the table of <c>min</c>: numbers &lt; booleans &lt; strings, empty loses to numbers, absent always loses.</summary>
    public static BinaryDispositionTable Min { get; } = new(
        "cc111aat1", "cc111aat1", "22c11aat1", "222vvaat1", "222vcaat1", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "22222aata");

    /// <summary>Gets the table of <c>max</c>: numbers &lt; booleans &lt; strings, empty wins over numbers, absent always loses.</summary>
    public static BinaryDispositionTable Max { get; } = new(
        "cc222aat1", "cc222aat1", "11c22aat1", "111v2aat1", "1111caat1", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "22222aata");
}
