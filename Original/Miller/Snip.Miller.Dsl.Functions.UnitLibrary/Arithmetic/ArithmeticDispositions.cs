namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// The disposition tables of Miller 6.24.0's arithmetic operators, transcribed from <c>pkg/bifs</c>
/// (<c>arithmetic.go</c>, <c>bits.go</c>, <c>mathlib.go</c>) with the bytes and funct rows and columns left
/// out; the null row and column are measured from mlr 6.24.0. Rows and columns run int, float, boolean,
/// empty, string, array, map, error, absent, null.
/// </summary>
internal static class ArithmeticDispositions
{
    /// <summary>Gets the table of <c>+</c>, <c>*</c> and <c>.+</c>: absent, empty or null beside a number gives the number.</summary>
    public static BinaryDispositionTable Plus { get; } = new(
        "cct1taat11", "cct1taat11", "tttttaattt", "22tvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "22tataataa", "22tttaata1");

    /// <summary>Gets the table of <c>-</c>: empty before a number gives the number negated, null before it the number as it is.</summary>
    public static BinaryDispositionTable Minus { get; } = new(
        "cct1taat11", "cct1taat11", "tttttaattt", "nntvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "22tataataa", "22tttaata1");

    /// <summary>Gets the table of <c>.*</c>: as <c>-</c>'s, except two nulls are a type error.</summary>
    public static BinaryDispositionTable DotTimes { get; } = new(
        "cct1taat11", "cct1taat11", "tttttaattt", "nntvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "22tataataa", "22tttaatat");

    /// <summary>Gets the table of <c>.-</c>: empty, absent or null before a number gives the number negated.</summary>
    public static BinaryDispositionTable DotMinus { get; } = new(
        "cct1taat11", "cct1taat11", "tttttaattt", "nntvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "nntataataa", "nntttaata1");

    /// <summary>Gets the table of <c>/</c>: empty wins, absent or null before a number gives zero, and null after one the number.</summary>
    public static BinaryDispositionTable Divide { get; } = new(
        "cctvtaat11", "cctvtaat11", "tttttaattt", "vvtvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "iftataataa", "iftttaatat");

    /// <summary>Gets the table of <c>//</c> and <c>%</c>: as <c>/</c>'s, except null beside a number is a type error.</summary>
    public static BinaryDispositionTable FloorDivide { get; } = new(
        "cctvtaat1t", "cctvtaat1t", "tttttaattt", "vvtvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "iftataataa", "tttttaatat");

    /// <summary>Gets the table of <c>./</c>: empty wins, absent before a number gives the number, and null beside one is a type error.</summary>
    public static BinaryDispositionTable DotDivide { get; } = new(
        "cctvtaat1t", "cctvtaat1t", "tttttaattt", "vvtvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "22tataataa", "tttttaatat");

    /// <summary>Gets the table of <c>**</c> and <c>pow</c>: collections and null are type errors, and absent wins over all but numbers.</summary>
    public static BinaryDispositionTable Power { get; } = new(
        "cctvtttt1t", "cctvtttt1t", "ttttttttat", "vvtvttttat", "ttttttttat", "ttttttttat", "ttttttttat", "ttttttttat", "ifaaaaaaaa", "ttttttttat");

    /// <summary>Gets the table of <c>&amp;</c>, <c>|</c>, <c>&lt;&lt;</c>, <c>&gt;&gt;</c> and <c>&gt;&gt;&gt;</c>: ints only.</summary>
    public static BinaryDispositionTable Bitwise { get; } = new(
        "cttvtaat1t", "tttvtaattt", "tttttaattt", "vvtvtaatat", "tttttaattt", "aaaaaaaaat", "aaaaaaaaat", "tttttaattt", "2ttataataa", "ttttttttat");

    /// <summary>Gets the table of <c>^</c>: as <c>&amp;</c>'s, except a collection before null gives absent.</summary>
    public static BinaryDispositionTable ExclusiveOr { get; } = new(
        "cttvtaat1t", "tttvtaattt", "tttttaattt", "vvtvtaatat", "tttttaattt", "aaaaaaaaaa", "aaaaaaaaaa", "tttttaattt", "2ttataataa", "ttttttttat");

    /// <summary>Gets the table of unary <c>+</c> and <c>-</c>: empty gives int zero, and null stays null.</summary>
    public static UnaryDispositionTable UnarySign { get; } = new("cctztaatan");

    /// <summary>Gets the table of <c>~</c>: ints only, empty stays empty, and null gives absent.</summary>
    public static UnaryDispositionTable Complement { get; } = new("cttvtaataa");

    /// <summary>Gets the table of <c>bitcount</c>: as <c>~</c>'s, except null gives int zero.</summary>
    public static UnaryDispositionTable BitCount { get; } = new("cttvtaataz");
}
