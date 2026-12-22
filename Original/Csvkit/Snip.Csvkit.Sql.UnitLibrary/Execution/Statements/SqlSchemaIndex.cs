using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>An index as <see cref="SqlCatalogue"/> lists it: made by CREATE INDEX, or by a UNIQUE or PRIMARY KEY constraint.</summary>
public sealed class SqlSchemaIndex : SqlSchemaObject
{
    private readonly SqlIndex index;

    /// <summary>Lists an index.</summary>
    internal SqlSchemaIndex(SqlIndex index)
        : base(index.Name, index.Table.Name, index.Sql)
    {
        this.index = index;
    }

    /// <inheritdoc/>
    public override string Type => "index";

    /// <summary>What orders the entries, one per value of a key.</summary>
    public IReadOnlyList<SqlIndexTerm> Terms =>
        [.. index.Keys.Parts.Select(part => new SqlIndexTerm(part.Collation, part.Direction == SqlSortDirection.Descending))];

    /// <summary>
    /// The index's entries, computed from the table's rows, in the order its b-tree holds them (<c>fileformat2.html</c>
    /// 2.4): by each term under its collation and direction, then by rowid. A partial index has only its own rows.
    /// </summary>
    /// <exception cref="SqlException">An indexed expression fails on a row, such as an integer overflow.</exception>
    public IReadOnlyList<SqlIndexEntry> Entries => index.Keys.EntriesInOrder();
}
