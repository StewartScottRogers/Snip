using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>The rows of a table that <see cref="SqlKeyLookup"/> can find by a key. A column is named by its position, and the rowid, when it is no column, by the one after the last.</summary>
internal interface ISqlKeyedRows
{
    /// <summary>How many rows there are.</summary>
    int Count { get; }

    /// <summary>What a row can be found by.</summary>
    IReadOnlyList<SqlRowKey> Keys { get; }

    /// <summary>Whether reading a column may compute it, and so fail: a VIRTUAL generated one.</summary>
    bool IsComputed(int column);

    /// <summary>The row with this rowid, which exists.</summary>
    IReadOnlyList<SqlValue> RowOf(long rowId);
}
