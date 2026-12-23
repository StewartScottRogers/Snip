using System.Text;
using Snip.Jq.Lexer;

namespace Snip.Jq.Parser;

/// <summary>
/// Parses jq programs as jq-1.8.2 does: the same grammar, trees, error messages and error recovery.
/// </summary>
public static class JqParser
{
    /// <summary>
    /// Parses a jq program.
    /// </summary>
    /// <param name="program">The program's text.</param>
    /// <returns>The syntax tree, or every error jq reports for the program.</returns>
    public static JqParseResult Parse(string program)
    {
        ArgumentNullException.ThrowIfNull(program);
        byte[] source = Encoding.UTF8.GetBytes(program);
        JqLexResult tokens = JqLexer.Tokenize(program);
        return new JqProgramParse(tokens.Tokens, source).Run();
    }
}
