using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// A hand-written catalogue standing in for the session's: tables by name, without regard to ASCII case, in the schema
/// <c>main</c> only, as the sqlite3 shell's <c>CREATE TABLE</c> and <c>INSERT</c> would leave them.
/// </summary>
internal sealed class FakeTableSource : ITableSource
{
    private readonly Dictionary<string, SqlTableContents> tables = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Adds a table: columns as <c>name affinity [collation]</c>, then rows of values.</summary>
    public FakeTableSource WithTable(string name, SqlTableColumn[] columns, params SqlValue[][] rows)
    {
        tables[name] = new SqlTableContents(columns, rows);
        return this;
    }

    public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table)
    {
        if (name.Schema is not null && !string.Equals(name.Schema, "main", StringComparison.OrdinalIgnoreCase))
        {
            table = null;
            return false;
        }

        return tables.TryGetValue(name.Name, out table);
    }
}
