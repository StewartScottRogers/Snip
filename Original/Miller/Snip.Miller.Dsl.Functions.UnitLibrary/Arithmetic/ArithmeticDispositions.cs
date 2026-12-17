namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// The disposition tables of Miller 6.24.0's arithmetic operators, transcribed from <c>pkg/bifs</c>
/// (<c>arithmetic.go</c>, <c>bits.go</c>, <c>mathlib.go</c>) with the bytes, funct and null rows and
/// columns left out. Rows and columns run int, float, boolean, empty, string, array, map, error, absent.
/// </summary>
internal static class ArithmeticDispositions
{
    /// <summary>Gets the table of <c>+</c>, <c>*</c> and <c>.+</c>: absent or empty beside a number gives the number.</summary>
    public static BinaryDispositionTable Plus { get; } = new(
        "cct1taat1", "cct1taat1", "tttttaatt", "22tvtaata", "tttttaatt", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "22tataata");

    /// <summary>Gets the table of <c>-</c> and <c>.*</c>: empty before a number gives the number negated.</summary>
    public static BinaryDispositionTable Minus { get; } = new(
        "cct1taat1", "cct1taat1", "tttttaatt", "nntvtaata", "tttttaatt", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "22tataata");

    /// <summary>Gets the table of <c>.-</c>: empty or absent before a number gives the number negated.</summary>
    public static BinaryDispositionTable DotMinus { get; } = new(
        "cct1taat1", "cct1taat1", "tttttaatt", "nntvtaata", "tttttaatt", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "nntataata");

    /// <summary>Gets the table of <c>/</c>, <c>//</c> and <c>%</c>: empty wins, and absent before a number gives zero.</summary>
    public static BinaryDispositionTable Divide { get; } = new(
        "cctvtaat1", "cctvtaat1", "tttttaatt", "vvtvtaata", "tttttaatt", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "iftataata");

    /// <summary>Gets the table of <c>./</c>: empty wins, and absent before a number gives the number.</summary>
    public static BinaryDispositionTable DotDivide { get; } = new(
        "cctvtaat1", "cctvtaat1", "tttttaatt", "vvtvtaata", "tttttaatt", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "22tataata");

    /// <summary>Gets the table of <c>**</c> and <c>pow</c>: collections are type errors, and absent wins over all but numbers.</summary>
    public static BinaryDispositionTable Power { get; } = new(
        "cctvtttt1", "cctvtttt1", "tttttttta", "vvtvtttta", "tttttttta", "tttttttta", "tttttttta", "tttttttta", "ifaaaaaaa");

    /// <summary>Gets the table of <c>&amp;</c>, <c>|</c>, <c>^</c>, <c>&lt;&lt;</c>, <c>&gt;&gt;</c> and <c>&gt;&gt;&gt;</c>: ints only.</summary>
    public static BinaryDispositionTable Bitwise { get; } = new(
        "cttvtaat1", "tttvtaatt", "tttttaatt", "vvtvtaata", "tttttaatt", "aaaaaaaaa", "aaaaaaaaa", "tttttaatt", "2ttataata");

    /// <summary>Gets the table of unary <c>+</c> and <c>-</c>: empty gives int zero.</summary>
    public static UnaryDispositionTable UnarySign { get; } = new("cctztaata");

    /// <summary>Gets the table of <c>~</c> and <c>bitcount</c>: ints only, and empty stays empty.</summary>
    public static UnaryDispositionTable UnaryBitwise { get; } = new("cttvtaata");
}
