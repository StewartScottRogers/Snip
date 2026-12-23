using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// The disposition tables of Miller 6.24.0's math functions, transcribed from <c>pkg/bifs/mathlib.go</c> and
/// <c>arithmetic.go</c> with the funct rows and columns left out; the null and bytes rows and columns are
/// measured from mlr 6.24.0. Rows and columns run int, float, boolean, empty, string, array, map, error,
/// absent, null, bytes.
/// </summary>
internal static class MathDispositions
{
    /// <summary>Gets Miller's <c>mudispo</c> and <c>imudispo</c>: empty stays empty and null null, collections and absent give absent.</summary>
    public static UnaryDispositionTable Unary { get; } = new("cctvtaatant");

    /// <summary>Gets the table of <c>atan2</c>: as <c>**</c>'s, except absent before a boolean is a type error.</summary>
    public static BinaryDispositionTable Atan2 { get; } = new(
        "cctvtttt1tt", "cctvtttt1tt", "ttttttttatt", "vvtvttttatt", "ttttttttatt", "ttttttttatt", "ttttttttatt", "ttttttttatt", "iftaaaaaaaa", "ttttttttatt", "ttttttttatt");

    /// <summary>Gets the table of <c>min</c>: numbers &lt; booleans &lt; strings, empty loses to numbers, null to both, absent always loses.</summary>
    public static BinaryDispositionTable Min { get; } = new(
        "cc111aat11t", "cc111aat11t", "22c11aat11t", "222vvaat11t", "222vcaat11t", "aaaaaaaaaat", "aaaaaaaaaat", "tttttaatttt", "22222aata2t", "22222aat11t", "ttttttttttt");

    /// <summary>Gets the table of <c>max</c>: numbers &lt; booleans &lt; strings, empty wins over numbers, null over all but absent, which it gives.</summary>
    public static BinaryDispositionTable Max { get; } = new(
        "cc222aat12t", "cc222aat12t", "11c22aat12t", "111v2aat12t", "1111caat12t", "aaaaaaaaaat", "aaaaaaaaaat", "tttttaatt2t", "22222aataat", "11111aa1a11", "ttttttttt2t");
}
