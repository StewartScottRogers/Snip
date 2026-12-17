namespace Snip.Jq.Lexer;

/// <summary>
/// The first lexical error in a jq program, with the place jq reports it at.
/// </summary>
/// <param name="Message">
/// The start of jq's message: <c>syntax error, unexpected INVALID_CHARACTER</c>,
/// <c>syntax error, unexpected end of file</c> (an unterminated string) or an escape error such as
/// <c>Invalid escape at line 1, column 4 (while parsing '"\q"')</c>. jq's parser follows a syntax error with what
/// it expected, which the parser knows and the lexer does not.
/// </param>
/// <param name="Start">The offset of the first byte jq marks under the error.</param>
/// <param name="End">The offset just past the last byte jq marks.</param>
/// <param name="Location">The line and column of <paramref name="Start"/>.</param>
public sealed record JqLexicalError(string Message, int Start, int End, JqSourceLocation Location);
