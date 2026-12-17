using System.Text;

namespace Snip.Jq.Lexer;

/// <summary>
/// Turns a jq program into tokens, as jq-1.8.2's <c>src/lexer.l</c> does.
/// </summary>
public static class JqLexer
{
    /// <summary>
    /// Splits a jq program into tokens, ending with <see cref="JqTokenKind.EndOfFile"/>, and finds its first
    /// lexical error.
    /// </summary>
    /// <param name="program">The jq program.</param>
    /// <returns>The tokens, the program's UTF-8 bytes and its first lexical error, if any.</returns>
    public static JqLexResult Tokenize(string program)
    {
        ArgumentNullException.ThrowIfNull(program);
        JqScanner scanner = new(Encoding.UTF8.GetBytes(program));
        return scanner.ScanAll();
    }
}
