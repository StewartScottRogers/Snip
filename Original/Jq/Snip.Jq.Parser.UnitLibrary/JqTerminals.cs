using Snip.Jq.Lexer;

namespace Snip.Jq.Parser;

/// <summary>
/// jq-1.8.2's terminal symbols: the bison symbol number of each lexer token kind, and the name a syntax error shows.
/// </summary>
internal static class JqTerminals
{
    /// <summary>The symbol number of <c>end of file</c>.</summary>
    internal const int EndOfFile = 0;

    /// <summary>The symbol number of bison's <c>error</c> token.</summary>
    internal const int Error = 1;

    /// <summary>The bison symbol number of each <see cref="JqTokenKind"/>, indexed by the kind.</summary>
    private static readonly int[] SymbolOfKind =
    [
        12, 11, 14, 17, 18, 16, 15, 19, 20, 21, 22, 26, 27, 25, 23, 24, 13, 28, 29, 30, 31, 32, 33, 34,
        35, 36, 37, 10, 38, 39, 40, 9, 41, 60, 59, 50, 62, 49, 63, 48, 53, 54, 55, 56, 57, 69, 51, 52,
        64, 61, 67, 65, 66, 68, 8, 7, 42, 43, 44, 45, 46, 4, 5, 6, 3, 0,
    ];

    /// <summary>Each terminal's name as bison's yytnamerr writes it in a syntax error, indexed by symbol number.</summary>
    private static readonly string[] Names =
    [
        "end of file", "error", "invalid token", "INVALID_CHARACTER", "IDENT", "FIELD", "BINDING", "LITERAL", "FORMAT", "..",
        "%=", "==", "!=", "//", "as", "def", "module", "import", "include", "if",
        "then", "else", "elif", "reduce", "foreach", "end", "and", "or", "try", "catch",
        "label", "break", "$__loc__", "|=", "+=", "-=", "*=", "/=", "//=", "<=",
        ">=", "?//", "QQSTRING_START", "QQSTRING_TEXT", "QQSTRING_INTERP_START", "QQSTRING_INTERP_END", "QQSTRING_END", "FUNCDEF", "'|'", "','",
        "'='", "'<'", "'>'", "'+'", "'-'", "'*'", "'/'", "'%'", "NONOPT", "'?'",
        "'.'", "'['", "';'", "':'", "'('", "')'", "']'", "'{'", "'}'", "'$'",
    ];

    /// <summary>Gets the number of token kinds the symbol map covers.</summary>
    internal static int KindCount => SymbolOfKind.Length;

    /// <summary>
    /// Gets the bison symbol number of a token kind.
    /// </summary>
    /// <param name="kind">The lexer's token kind.</param>
    /// <returns>The symbol number jq's grammar tables use.</returns>
    internal static int SymbolOf(JqTokenKind kind) => SymbolOfKind[(int)kind];

    /// <summary>
    /// Gets the name a syntax error shows for a terminal.
    /// </summary>
    /// <param name="symbol">The terminal's symbol number.</param>
    /// <returns>The name, as jq prints it.</returns>
    internal static string NameOf(int symbol) => Names[symbol];
}
