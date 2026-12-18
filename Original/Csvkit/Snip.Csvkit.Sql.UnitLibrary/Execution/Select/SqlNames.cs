using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>How SQLite compares the names of tables, columns and aliases: without regard to ASCII case.</summary>
internal static class SqlNames
{
    /// <summary>True when the two names are the same but for ASCII case.</summary>
    internal static bool Match(string left, string right) =>
        string.Equals(SqlAsciiCase.ToUpper(left), SqlAsciiCase.ToUpper(right), StringComparison.Ordinal);
}
