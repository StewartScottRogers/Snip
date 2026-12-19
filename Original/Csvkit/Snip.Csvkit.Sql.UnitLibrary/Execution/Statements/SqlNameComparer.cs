using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Compares table, index, column and savepoint names as SQLite does: ASCII letters without regard to case, every other
/// character exactly (<c>lang_createtable.html</c>; observed: <c>CREATE TABLE T</c> after <c>t</c> already exists).
/// </summary>
internal sealed class SqlNameComparer : IEqualityComparer<string>
{
    /// <summary>The one instance.</summary>
    internal static SqlNameComparer Instance { get; } = new();

    /// <inheritdoc/>
    public bool Equals(string? x, string? y) =>
        string.Equals(x is null ? null : SqlAsciiCase.ToUpper(x), y is null ? null : SqlAsciiCase.ToUpper(y), StringComparison.Ordinal);

    /// <inheritdoc/>
    public int GetHashCode(string obj) => StringComparer.Ordinal.GetHashCode(SqlAsciiCase.ToUpper(obj));
}
