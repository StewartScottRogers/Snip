namespace Snip.Csvkit.Sql.Lexing;

/// <summary>One token of SQL text.</summary>
/// <param name="Kind">What the token is.</param>
/// <param name="Text">The token exactly as it appears in the SQL text, quotes and underscores included.</param>
/// <param name="Value">
/// What the token stands for: a keyword in upper case; an identifier or string with its quotes removed and doubled
/// quotes collapsed; a number without its digit separators; a BLOB's hexadecimal digits; otherwise the text.
/// </param>
/// <param name="Offset">The zero-based index of the token's first character in the SQL text.</param>
public sealed record SqlToken(SqlTokenKind Kind, string Text, string Value, int Offset);
