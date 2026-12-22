using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// The disposition tables of Miller 6.24.0's math functions, transcribed from <c>pkg/bifs/mathlib.go</c> and
/// <c>arithmetic.go</c> with the bytes and funct rows and columns left out; the null row and column are
/// measured from mlr 6.24.0. Rows and columns run int, float, boolean, empty, string, array, map, error,
/// absent, null.
/// </summary>
internal static class MathDispositions
{
    /// <summary>Gets Miller's <c>mudispo</c> and <c>imudispo</c>: empty stays empty and null null, collections and absent give absent.</summary>
    public static UnaryDispositionTable Unary { get; } = new("cctvtaatan");

    /// <summary>Gets the table of <c>atan2</c>: as <c>**</c>'s, except absent before a boolean is a type error.</summary>
    public static BinaryDispositionTable Atan2 { get; } = new(
        "cctvtttt1t", "cctvtttt1t", "ttttttttat", "vvtvttttat", "ttttttttat", "ttttttttat", "ttttttttat", "ttttttttat", "iftaaaaaaa", "ttttttttat");

    /// <summary>Gets the table of <c>min</c>: numbers &lt; booleans &lt; strings, empty loses to numbers, null to both, absent always loses.</summary>
    public static BinaryDispositionTable Min { get; } = new(
        "cc111aat11", "cc111aat11", "22c11aat11", "222vvaat11", "222vcaat11", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "22222aata2", "22222aat11");

    /// <summary>Gets the table of <c>max</c>: numbers &lt; booleans &lt; strings, empty wins over numbers, null over all but absent, which it gives.</summary>
    public static BinaryDispositionTable Max { get; } = new(
        "cc222aat12", "cc222aat12", "11c22aat12", "111v2aat12", "1111caat12", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaatt2", "22222aataa", "11111aa1a1");
}
