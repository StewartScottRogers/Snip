namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// The disposition tables of Miller 6.24.0's arithmetic operators, transcribed from <c>pkg/bifs</c>
/// (<c>arithmetic.go</c>, <c>bits.go</c>, <c>mathlib.go</c>); the null, bytes and funct rows and columns are
/// measured from mlr 6.24.0. Rows and columns run int, float, boolean, empty, string, array, map, error, absent,
/// null, bytes, funct.
/// </summary>
internal static class ArithmeticDispositions
{
    /// <summary>Gets the table of <c>+</c>, <c>*</c> and <c>.+</c>: absent, empty or null beside a number gives the number.</summary>
    public static BinaryDispositionTable Plus { get; } = new(
        "cct1taat11tt", "cct1taat11tt", "tttttaattttt", "22tvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "22tataataatt", "22tttaata1tt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>-</c>: empty before a number gives the number negated, null before it the number as it is.</summary>
    public static BinaryDispositionTable Minus { get; } = new(
        "cct1taat11tt", "cct1taat11tt", "tttttaattttt", "nntvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "22tataataatt", "22tttaata1tt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>.*</c>: as <c>-</c>'s, except two nulls are a type error.</summary>
    public static BinaryDispositionTable DotTimes { get; } = new(
        "cct1taat11tt", "cct1taat11tt", "tttttaattttt", "nntvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "22tataataatt", "22tttaatattt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>.-</c>: empty, absent or null before a number gives the number negated.</summary>
    public static BinaryDispositionTable DotMinus { get; } = new(
        "cct1taat11tt", "cct1taat11tt", "tttttaattttt", "nntvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "nntataataatt", "nntttaata1tt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>/</c>: empty wins, absent or null before a number gives zero, and null after one the number.</summary>
    public static BinaryDispositionTable Divide { get; } = new(
        "cctvtaat11tt", "cctvtaat11tt", "tttttaattttt", "vvtvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "iftataataatt", "iftttaatattt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>//</c> and <c>%</c>: as <c>/</c>'s, except null beside a number is a type error.</summary>
    public static BinaryDispositionTable FloorDivide { get; } = new(
        "cctvtaat1ttt", "cctvtaat1ttt", "tttttaattttt", "vvtvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "iftataataatt", "tttttaatattt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>./</c>: empty wins, absent before a number gives the number, and null beside one is a type error.</summary>
    public static BinaryDispositionTable DotDivide { get; } = new(
        "cctvtaat1ttt", "cctvtaat1ttt", "tttttaattttt", "vvtvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "22tataataatt", "tttttaatattt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>**</c> and <c>pow</c>: collections and null are type errors, and absent wins over all but numbers.</summary>
    public static BinaryDispositionTable Power { get; } = new(
        "cctvtttt1ttt", "cctvtttt1ttt", "ttttttttattt", "vvtvttttattt", "ttttttttattt", "ttttttttattt", "ttttttttattt", "ttttttttattt", "ifaaaaaaaaaa", "ttttttttattt", "ttttttttattt", "ttttttttattt");

    /// <summary>Gets the table of <c>&amp;</c>, <c>|</c>, <c>&lt;&lt;</c>, <c>&gt;&gt;</c> and <c>&gt;&gt;&gt;</c>: ints only.</summary>
    public static BinaryDispositionTable Bitwise { get; } = new(
        "cttvtaat1ttt", "tttvtaattttt", "tttttaattttt", "vvtvtaatattt", "tttttaattttt", "aaaaaaaaattt", "aaaaaaaaattt", "tttttaattttt", "2ttataataatt", "ttttttttattt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of <c>^</c>: as <c>&amp;</c>'s, except a collection before null gives absent.</summary>
    public static BinaryDispositionTable ExclusiveOr { get; } = new(
        "cttvtaat1ttt", "tttvtaattttt", "tttttaattttt", "vvtvtaatattt", "tttttaattttt", "aaaaaaaaaatt", "aaaaaaaaaatt", "tttttaattttt", "2ttataataatt", "ttttttttattt", "tttttttttttt", "tttttttttttt");

    /// <summary>Gets the table of unary <c>+</c> and <c>-</c>: empty gives int zero, and null stays null.</summary>
    public static UnaryDispositionTable UnarySign { get; } = new("cctztaatantt");

    /// <summary>Gets the table of <c>~</c>: ints only, empty stays empty, and null gives absent.</summary>
    public static UnaryDispositionTable Complement { get; } = new("cttvtaataatt");

    /// <summary>Gets the table of <c>bitcount</c>: as <c>~</c>'s, except null gives int zero.</summary>
    public static UnaryDispositionTable BitCount { get; } = new("cttvtaataztt");
}
