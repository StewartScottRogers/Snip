using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// The disposition tables of Miller 6.24.0's math functions, transcribed from <c>pkg/bifs/mathlib.go</c> and
/// <c>arithmetic.go</c>; the null, bytes and funct rows and columns are measured from mlr 6.24.0. Rows and
/// columns run int, float, boolean, empty, string, array, map, error, absent, null, bytes, funct.
/// </summary>
internal static class MathDispositions
{
    /// <summary>Gets Miller's <c>mudispo</c> and <c>imudispo</c>: empty stays empty and null null, collections and absent give absent.</summary>
    public static UnaryDispositionTable Unary { get; } = new("cctvtaatantt");

    /// <summary>Gets the table of <c>atan2</c>: as <c>**</c>'s, except absent before a boolean is a type error.</summary>
    public static BinaryDispositionTable Atan2 { get; } = new(
        "cctvtttt1ttt", "cctvtttt1ttt", "ttttttttattt", "vvtvttttattt", "ttttttttattt", "ttttttttattt", "ttttttttattt", "ttttttttattt", "iftaaaaaaaaa", "ttttttttattt", "ttttttttattt", "ttttttttattt");

    /// <summary>Gets the table of <c>min</c>: numbers &lt; booleans &lt; strings, empty loses to numbers, null to both, absent always loses.</summary>
    public static BinaryDispositionTable Min { get; } = new(
        "cc111aat11tt", "cc111aat11tt", "22c11aat11tt", "222vvaat11tt", "222vcaat11tt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "22222aata2tt", "22222aat11tt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>max</c>: numbers &lt; booleans &lt; strings, empty wins over numbers, null over all but absent, which it gives, and bytes, a type error.</summary>
    public static BinaryDispositionTable Max { get; } = new(
        "cc222aat12tt", "cc222aat12tt", "11c22aat12tt", "111v2aat12tt", "1111caat12tt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaatt2tt", "22222aataatt", "11111aa1a1tt", "ttttttttt2tt", "ttttttttt2tt");
}
