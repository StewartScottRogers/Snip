namespace Snip.Csvkit.Sql.Lexing;

/// <summary>What one scanner found from a start index: the token's kind, the index just past it and its value.</summary>
/// <param name="Kind">The token's kind; ignored when <paramref name="IsUnrecognized"/>.</param>
/// <param name="End">The index just past the token's last character.</param>
/// <param name="Value">The token's value (see <see cref="SqlToken.Value"/>).</param>
/// <param name="IsUnrecognized">True when SQLite's tokenizer would call the characters up to <paramref name="End"/> an unrecognized token.</param>
internal readonly record struct SqlScan(SqlTokenKind Kind, int End, string Value, bool IsUnrecognized)
{
    /// <summary>A token SQLite does not recognize, running up to <paramref name="end"/>.</summary>
    /// <param name="end">The index just past the unrecognized characters.</param>
    /// <returns>The scan.</returns>
    internal static SqlScan Unrecognized(int end) => new(SqlTokenKind.EndOfInput, end, string.Empty, true);

    /// <summary>A recognized token.</summary>
    /// <param name="kind">The token's kind.</param>
    /// <param name="end">The index just past the token.</param>
    /// <param name="value">The token's value.</param>
    /// <returns>The scan.</returns>
    internal static SqlScan Recognized(SqlTokenKind kind, int end, string value) => new(kind, end, value, false);
}
