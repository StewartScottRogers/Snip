namespace Snip.Jq.Lexer;

/// <summary>
/// One token of a jq program, with its place in the program's UTF-8 bytes, as jq's lexer locates tokens.
/// </summary>
/// <param name="Kind">The kind of token.</param>
/// <param name="Start">The offset of the token's first byte in the program's UTF-8 bytes.</param>
/// <param name="End">The offset just past the token's last byte.</param>
/// <param name="Text">The token's source text; empty for <see cref="JqTokenKind.EndOfFile"/>.</param>
/// <param name="Value">
/// The name of an identifier, field, binding or format, the text of a number, or the decoded text of a string
/// run; <see langword="null"/> for every other kind, and for a run of escapes jq cannot decode.
/// </param>
/// <param name="EscapeError">
/// For a run of escapes jq cannot decode, jq's message, such as
/// <c>Invalid escape at line 1, column 4 (while parsing '"\q"')</c>; otherwise <see langword="null"/>.
/// </param>
public sealed record JqToken(JqTokenKind Kind, int Start, int End, string Text, string? Value, string? EscapeError);
