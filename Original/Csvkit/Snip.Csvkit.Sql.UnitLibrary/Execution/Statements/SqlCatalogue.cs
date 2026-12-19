using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// An in-memory database: the tables and indexes of the schemas <c>main</c> and <c>temp</c>, and the open transaction.
/// Every change goes through it, so it can be undone (<c>lang_transaction.html</c>). As an <see cref="ITableSource"/> it
/// gives the SELECT executor each table's rows in rowid order; an unqualified name finds a <c>temp</c> table before a
/// <c>main</c> one (<c>lang_naming.html</c>).
/// </summary>
public sealed class SqlCatalogue : ITableSource
{
    /// <summary>The schema of ordinary tables.</summary>
    internal const string MainSchema = "main";

    /// <summary>The schema of <c>CREATE TEMP</c> tables.</summary>
    internal const string TempSchema = "temp";

    private readonly Dictionary<string, Dictionary<string, SqlTable>> tablesBySchema = new(SqlNameComparer.Instance)
    {
        [MainSchema] = new(SqlNameComparer.Instance),
        [TempSchema] = new(SqlNameComparer.Instance),
    };

    private readonly Dictionary<string, Dictionary<string, SqlIndex>> indexesBySchema = new(SqlNameComparer.Instance)
    {
        [MainSchema] = new(SqlNameComparer.Instance),
        [TempSchema] = new(SqlNameComparer.Instance),
    };

    /// <summary>Creates an empty database with no transaction open.</summary>
    public SqlCatalogue()
    {
        Transaction = new SqlTransactionState(Journal);
    }

    /// <summary>Whether a transaction is open (BEGIN, or a SAVEPOINT outside one, not yet committed or rolled back).</summary>
    public bool IsInTransaction => Transaction.IsActive;

    /// <summary>What undoes each change of the open transaction or statement.</summary>
    internal SqlJournal Journal { get; } = new();

    /// <summary>The open transaction and its savepoints.</summary>
    internal SqlTransactionState Transaction { get; }

    /// <inheritdoc/>
    public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table)
    {
        ArgumentNullException.ThrowIfNull(name);
        table = FindTable(name)?.Contents;
        return table is not null;
    }

    /// <summary>The name as SQLite's messages write it: <c>schema.name</c> when a schema was written.</summary>
    internal static string Qualified(SqlQualifiedName name) => name.Schema is null ? name.Name : $"{name.Schema}.{name.Name}";

    /// <summary>Whether a schema of this name exists: <c>main</c> or <c>temp</c>.</summary>
    internal bool IsSchema(string schema) => tablesBySchema.ContainsKey(schema);

    /// <summary>The table of this name, or null.</summary>
    internal SqlTable? FindTable(SqlQualifiedName name) =>
        Find(tablesBySchema, name, out _);

    /// <summary>The table of this name, else <c>no such table: name</c>.</summary>
    internal SqlTable RequireTable(SqlQualifiedName name) =>
        FindTable(name) ?? throw new SqlException($"no such table: {Qualified(name)}");

    /// <summary>The index of this name, or null; <paramref name="schema"/> is the one it is in.</summary>
    internal SqlIndex? FindIndex(SqlQualifiedName name, out string schema) => Find(indexesBySchema, name, out schema);

    /// <summary>Whether a table of this name is in the schema.</summary>
    internal bool HasTable(string schema, string name) => tablesBySchema[schema].ContainsKey(name);

    /// <summary>Whether an index of this name is in the schema.</summary>
    internal bool HasIndex(string schema, string name) => indexesBySchema[schema].ContainsKey(name);

    /// <summary>The indexes made on a table.</summary>
    internal IEnumerable<(string Schema, SqlIndex Index)> IndexesOf(SqlTable table) =>
        indexesBySchema.SelectMany(schema => schema.Value.Values.Where(index => index.Table == table).Select(index => (schema.Key, index)));

    /// <summary>Adds a table to its schema.</summary>
    internal void AddTable(SqlTable table)
    {
        Dictionary<string, SqlTable> tables = tablesBySchema[table.Schema];
        tables.Add(table.Name, table);
        Journal.Record(() => tables.Remove(table.Name));
    }

    /// <summary>Removes a table from its schema.</summary>
    internal void RemoveTable(SqlTable table)
    {
        Dictionary<string, SqlTable> tables = tablesBySchema[table.Schema];
        tables.Remove(table.Name);
        Journal.Record(() => tables.Add(table.Name, table));
    }

    /// <summary>Adds an index to a schema, and its keys to its table when it is UNIQUE.</summary>
    internal void AddIndex(string schema, SqlIndex index)
    {
        Dictionary<string, SqlIndex> indexes = indexesBySchema[schema];
        indexes.Add(index.Name, index);
        Journal.Record(() => indexes.Remove(index.Name));
        if (index.Unique is not null)
        {
            AttachUnique(index.Table, index.Unique);
        }
    }

    /// <summary>Removes an index from its schema, and its keys from its table.</summary>
    internal void RemoveIndex(string schema, SqlIndex index)
    {
        Dictionary<string, SqlIndex> indexes = indexesBySchema[schema];
        indexes.Remove(index.Name);
        Journal.Record(() => indexes.Add(index.Name, index));
        if (index.Unique is SqlUniqueIndex unique)
        {
            int position = index.Table.UniqueIndexes.IndexOf(unique);
            index.Table.UniqueIndexes.RemoveAt(position);
            Journal.Record(() => index.Table.UniqueIndexes.Insert(position, unique));
        }
    }

    /// <summary>Adds a unique constraint's or index's keys to a table, whose rows it must already hold.</summary>
    internal void AttachUnique(SqlTable table, SqlUniqueIndex unique)
    {
        table.UniqueIndexes.Add(unique);
        Journal.Record(() => table.UniqueIndexes.Remove(unique));
    }

    /// <summary>Stores a row under a rowid, replacing any row there.</summary>
    internal void PutRow(SqlTable table, long rowId, SqlValue[] row)
    {
        SqlValue[]? previous = table.Put(rowId, row);
        Journal.Record(previous is null ? () => table.Remove(rowId) : () => table.Put(rowId, previous));
    }

    /// <summary>Removes the row with this rowid, which must be there.</summary>
    internal void RemoveRow(SqlTable table, long rowId)
    {
        SqlValue[] previous = table.Remove(rowId)!;
        Journal.Record(() => table.Put(rowId, previous));
    }

    private static T? Find<T>(Dictionary<string, Dictionary<string, T>> bySchema, SqlQualifiedName name, out string schema)
        where T : class
    {
        string[] candidates = name.Schema is null ? [TempSchema, MainSchema] : [name.Schema];
        foreach (string candidate in candidates)
        {
            if (bySchema.TryGetValue(candidate, out Dictionary<string, T>? objects) && objects.TryGetValue(name.Name, out T? found))
            {
                schema = candidate;
                return found;
            }
        }

        schema = MainSchema;
        return null;
    }
}
