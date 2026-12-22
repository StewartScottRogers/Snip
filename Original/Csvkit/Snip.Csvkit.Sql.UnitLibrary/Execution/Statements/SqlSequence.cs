using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The <c>sqlite_sequence</c> table (<c>autoinc.html</c>): made in a schema with its first AUTOINCREMENT table, one row
/// <c>(name, seq)</c> per such table once it has had a row, holding the largest rowid it ever held. A user may read and
/// change it as any table.
/// </summary>
internal static class SqlSequence
{
    /// <summary>The table's name.</summary>
    internal const string TableName = "sqlite_sequence";

    /// <summary>Makes <c>sqlite_sequence</c> in the schema if it is not there.</summary>
    internal static void Ensure(SqlCatalogue catalogue, string schema)
    {
        if (!catalogue.HasTableOrView(schema, TableName))
        {
            SqlColumnSchema[] columns = [Column("name"), Column("seq")];
            catalogue.AddTable(new SqlTable(schema, TableName, columns, SqlTableKey.RowIdOnly, [], "CREATE TABLE sqlite_sequence(name,seq)"));
        }
    }

    /// <summary>The largest rowid the table ever held, 0 before its first row.</summary>
    internal static long Read(SqlCatalogue catalogue, SqlTable table)
    {
        (SqlTable sequence, long? rowId) = Find(catalogue, table);
        SqlValue seq = rowId is long found ? sequence.FindRow(found)![1] : SqlValue.Null;
        return seq.StorageClass == SqlStorageClass.Integer ? seq.Integer : 0;
    }

    /// <summary>Raises the table's sequence to a rowid it now holds, if that is larger.</summary>
    internal static void Note(SqlCatalogue catalogue, SqlTable table, long rowId)
    {
        if (!table.Key.IsAutoincrement || rowId <= Read(catalogue, table))
        {
            return;
        }

        (SqlTable sequence, long? existing) = Find(catalogue, table);
        long sequenceRowId = existing ?? SqlRowIds.Next(catalogue, sequence);
        catalogue.PutRow(sequence, sequenceRowId, [SqlValue.FromText(table.Name), SqlValue.FromInteger(rowId)]);
    }

    /// <summary>Removes a dropped table's row.</summary>
    internal static void Forget(SqlCatalogue catalogue, SqlTable table)
    {
        if (!table.Key.IsAutoincrement)
        {
            return;
        }

        (SqlTable sequence, long? rowId) = Find(catalogue, table);
        if (rowId is long found)
        {
            catalogue.RemoveRow(sequence, found);
        }
    }

    private static (SqlTable Sequence, long? RowId) Find(SqlCatalogue catalogue, SqlTable table)
    {
        SqlTable sequence = catalogue.FindTable(new SqlQualifiedName(table.Schema, TableName))!;
        foreach (long rowId in sequence.RowIds)
        {
            SqlValue name = sequence.FindRow(rowId)![0];
            if (name.StorageClass == SqlStorageClass.Text && SqlNameComparer.Instance.Equals(name.Text, table.Name))
            {
                return (sequence, rowId);
            }
        }

        return (sequence, null);
    }

    private static SqlColumnSchema Column(string name) =>
        new(name, string.Empty, SqlAffinity.Blob, SqlCollations.Binary, null, false, null);
}
