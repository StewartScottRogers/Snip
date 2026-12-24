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

    /// <summary>What orders the entries, one per value of an entry: the indexed terms, then what names the row.</summary>
    public IReadOnlyList<SqlIndexTerm> Terms => index.Keys.EntryTerms;

    /// <summary>
    /// The index's entries, computed from the table's rows, in the order its b-tree holds them (<c>fileformat2.html</c>
    /// 2.5): by each of <see cref="Terms"/> under its collation and direction. A partial index has only its own rows.
    /// </summary>
    /// <exception cref="SqlException">An indexed expression fails on a row, such as an integer overflow.</exception>
    public IReadOnlyList<SqlIndexEntry> Entries => index.Keys.EntriesInOrder();
}
