namespace Snip.Jq.Parser;

/// <summary>
/// One error jq's parser reports for a program, with the byte span it underlines.
/// </summary>
/// <param name="Message">The message, as jq prints it after <c>jq: error: </c>.</param>
/// <param name="Start">The byte offset where the underlined span starts.</param>
/// <param name="End">The byte offset just past the underlined span.</param>
public sealed record JqSyntaxError(string Message, int Start, int End);
