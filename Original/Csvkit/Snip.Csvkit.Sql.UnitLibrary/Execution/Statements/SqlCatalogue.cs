using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// An in-memory database: the tables, indexes, views and triggers of the schemas <c>main</c> and <c>temp</c>, and the open transaction.
/// Every change goes through it, so it can be undone (<c>lang_transaction.html</c>). As an <see cref="ITableSource"/> it
/// gives the SELECT executor each table's rows in scan order; an unqualified name finds a <c>temp</c> table before a
/// <c>main</c> one (<c>lang_naming.html</c>).
/// </summary>
public sealed class SqlCatalogue : ITableSource
{
    /// <summary>The schema of ordinary tables.</summary>
    internal const string MainSchema = "main";

    /// <summary>The schema of <c>CREATE TEMP</c> tables.</summary>
    internal const string TempSchema = "temp";

    private readonly Dictionary<string, Dictionary<string, SqlTableOrView>> tablesBySchema = new(SqlNameComparer.Instance)
    {
        [MainSchema] = new(SqlNameComparer.Instance),
        [TempSchema] = new(SqlNameComparer.Instance),
    };

    private readonly Dictionary<string, Dictionary<string, SqlIndex>> indexesBySchema = new(SqlNameComparer.Instance)
    {
        [MainSchema] = new(SqlNameComparer.Instance),
        [TempSchema] = new(SqlNameComparer.Instance),
    };

    private readonly Dictionary<string, Dictionary<string, SqlTrigger>> triggersBySchema = new(SqlNameComparer.Instance)
    {
        [MainSchema] = new(SqlNameComparer.Instance),
        [TempSchema] = new(SqlNameComparer.Instance),
    };

    private readonly HashSet<string> unloadedTriggers = new(SqlNameComparer.Instance);

    // Each schema's sqlite_schema: its tables, indexes, views and triggers in creation order, which is that table's rowid order.
    private readonly Dictionary<string, List<SqlSchemaObject>> objectsBySchema = new(SqlNameComparer.Instance)
    {
        [MainSchema] = [],
        [TempSchema] = [],
    };

    /// <summary>Creates an empty database with no transaction open.</summary>
    public SqlCatalogue()
    {
        Transaction = new SqlTransactionState(Journal);
    }

    /// <summary>Whether a transaction is open (BEGIN, or a SAVEPOINT outside one, not yet committed or rolled back).</summary>
    public bool IsInTransaction => Transaction.IsActive;

    /// <summary>The tables, indexes, views and triggers a database file holds, in creation order, as <c>sqlite_schema</c> lists them.</summary>
    public IReadOnlyList<SqlSchemaObject> MainObjects => [.. objectsBySchema[MainSchema]];

    /// <summary>The <c>CREATE TEMP</c> tables and their indexes, and <c>CREATE TEMP</c> views, in creation order, as <c>sqlite_temp_schema</c> lists them.</summary>
    public IReadOnlyList<SqlSchemaObject> TempObjects => [.. objectsBySchema[TempSchema]];

    /// <summary>What undoes each change of the open transaction or statement.</summary>
    internal SqlJournal Journal { get; } = new();

    /// <summary>The open transaction and its savepoints.</summary>
    internal SqlTransactionState Transaction { get; }

    /// <summary>Finds a table, or a schema table. A view is not one: it has no rows until a statement runs its SELECT.</summary>
    /// <param name="name">The name as written.</param>
    /// <param name="table">The table's columns and rows, or <see langword="null"/>.</param>
    /// <returns>False when no table has the name.</returns>
    public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table)
    {
        ArgumentNullException.ThrowIfNull(name);
        table = FindTable(name)?.Contents ?? FindSchemaTable(name);
        return table is not null;
    }

    /// <summary>The name as SQLite's messages write it: <c>schema.name</c> when a schema was written.</summary>
    internal static string Qualified(SqlQualifiedName name) => name.Schema is null ? name.Name : $"{name.Schema}.{name.Name}";

    /// <summary>Whether a schema of this name exists: <c>main</c> or <c>temp</c>.</summary>
    internal bool IsSchema(string schema) => tablesBySchema.ContainsKey(schema);

    /// <summary>The table or view of this name, or null; a TEMP one hides one in <c>main</c>.</summary>
    internal SqlTableOrView? FindTableOrView(SqlQualifiedName name) => Find(tablesBySchema, name, out _);

    /// <summary>The table of this name, or null when there is none or the name is a view's.</summary>
    internal SqlTable? FindTable(SqlQualifiedName name) => FindTableOrView(name) as SqlTable;

    /// <summary>
    /// The table of this name to write to, else <c>no such table: name</c>, <c>cannot modify v because it is a view</c>, or
    /// <c>table sqlite_master may not be modified</c> for a schema table (observed).
    /// </summary>
    internal SqlTable RequireTable(SqlQualifiedName name) => FindTableOrView(name) switch
    {
        SqlTable table => table,
        SqlTableOrView view => throw new SqlException($"cannot modify {view.Name} because it is a view"),
        null => throw new SqlException(SqlSchemaTables.SchemaListedBy(name) is string schema
            ? $"table {SqlSchemaTables.NameInMessages(schema)} may not be modified"
            : $"no such table: {Qualified(name)}"),
    };

    /// <summary>The index of this name, or null; <paramref name="schema"/> is the one it is in.</summary>
    internal SqlIndex? FindIndex(SqlQualifiedName name, out string schema) => Find(indexesBySchema, name, out schema);

    /// <summary>The trigger of this name, or null. Triggers have names of their own: a table, view or index may share one (observed).</summary>
    internal SqlTrigger? FindTrigger(SqlQualifiedName name) => Find(triggersBySchema, name, out _);

    /// <summary>Whether the database file has a trigger of this name in <c>main</c> that could not be loaded.</summary>
    internal bool IsUnloadedTrigger(SqlQualifiedName name) =>
        unloadedTriggers.Contains(name.Name) && SqlNameComparer.Instance.Equals(name.Schema ?? MainSchema, MainSchema);

    /// <summary>Whether a table or view of this name is in the schema.</summary>
    internal bool HasTableOrView(string schema, string name) => tablesBySchema[schema].ContainsKey(name);

    /// <summary>Whether an index of this name is in the schema.</summary>
    internal bool HasIndex(string schema, string name) => indexesBySchema[schema].ContainsKey(name);

    /// <summary>The indexes made on a table.</summary>
    internal IEnumerable<(string Schema, SqlIndex Index)> IndexesOf(SqlTable table) =>
        indexesBySchema.SelectMany(schema => schema.Value.Values.Where(index => index.Table == table).Select(index => (schema.Key, index)));

    /// <summary>Adds a table to its schema.</summary>
    internal void AddTable(SqlTable table) => Add(table, new SqlSchemaTable(table));

    /// <summary>Adds a view to its schema.</summary>
    internal void AddView(SqlView view) => Add(view, new SqlSchemaView(view));

    /// <summary>Adds a trigger to its schema, and to the table or view it is on.</summary>
    internal void AddTrigger(SqlTrigger trigger)
    {
        Dictionary<string, SqlTrigger> triggers = triggersBySchema[trigger.Schema];
        triggers.Add(trigger.Name, trigger);
        trigger.On.Triggers.Add(trigger);
        Journal.Record(() =>
        {
            triggers.Remove(trigger.Name);
            trigger.On.Triggers.Remove(trigger);
        });
        ListLast(trigger.Schema, new SqlSchemaTrigger(trigger));
    }

    /// <summary>Removes a trigger from its schema, and from the table or view it is on.</summary>
    internal void RemoveTrigger(SqlTrigger trigger)
    {
        Dictionary<string, SqlTrigger> triggers = triggersBySchema[trigger.Schema];
        int position = trigger.On.Triggers.IndexOf(trigger);
        triggers.Remove(trigger.Name);
        trigger.On.Triggers.RemoveAt(position);
        Journal.Record(() =>
        {
            triggers.Add(trigger.Name, trigger);
            trigger.On.Triggers.Insert(position, trigger);
        });
        Unlist(trigger.Schema, trigger.Name, isTrigger: true);
    }

    /// <summary>Notes a trigger of the database file that could not be loaded, so that a DROP of it does not seem to work.</summary>
    internal void NoteUnloadedTrigger(string name) => unloadedTriggers.Add(name);

    /// <summary>Removes a table or view from its schema, and its triggers with it.</summary>
    internal void RemoveTableOrView(SqlTableOrView table)
    {
        foreach (SqlTrigger trigger in table.Triggers.ToArray())
        {
            RemoveTrigger(trigger);
        }

        Dictionary<string, SqlTableOrView> tables = tablesBySchema[table.Schema];
        tables.Remove(table.Name);
        Journal.Record(() => tables.Add(table.Name, table));
        Unlist(table.Schema, table.Name, isTrigger: false);
    }

    /// <summary>
    /// Adds an index to a schema, and its keys to its table when it is UNIQUE. The PRIMARY KEY of a WITHOUT ROWID table has its
    /// name there but is not listed.
    /// </summary>
    internal void AddIndex(string schema, SqlIndex index)
    {
        Dictionary<string, SqlIndex> indexes = indexesBySchema[schema];
        indexes.Add(index.Name, index);
        Journal.Record(() => indexes.Remove(index.Name));
        if (!index.IsItsTable)
        {
            ListLast(schema, new SqlSchemaIndex(index));
        }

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
        if (!index.IsItsTable)
        {
            Unlist(schema, index.Name, isTrigger: false);
        }

        if (index.Unique is SqlUniqueIndex unique)
        {
            int position = index.Table.UniqueIndexes.IndexOf(unique);
            index.Table.UniqueIndexes.RemoveAt(position);
            Journal.Record(() => index.Table.UniqueIndexes.Insert(position, unique));
        }
    }

    /// <summary>Adds a UNIQUE index's keys to a table, whose rows it must already hold.</summary>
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

    private SqlTableContents? FindSchemaTable(SqlQualifiedName name) =>
        SqlSchemaTables.SchemaListedBy(name) is string schema ? SqlSchemaTables.ContentsOf(objectsBySchema[schema]) : null;

    private void Add(SqlTableOrView table, SqlSchemaObject listed)
    {
        Dictionary<string, SqlTableOrView> tables = tablesBySchema[table.Schema];
        tables.Add(table.Name, table);
        Journal.Record(() => tables.Remove(table.Name));
        ListLast(table.Schema, listed);
    }

    private void ListLast(string schema, SqlSchemaObject schemaObject)
    {
        List<SqlSchemaObject> objects = objectsBySchema[schema];
        schemaObject.RowId = objects.Count == 0 ? 1 : objects[^1].RowId + 1;
        objects.Add(schemaObject);
        Journal.Record(() => objects.Remove(schemaObject));
    }

    private void Unlist(string schema, string name, bool isTrigger)
    {
        List<SqlSchemaObject> objects = objectsBySchema[schema];
        int position = objects.FindIndex(schemaObject => schemaObject is SqlSchemaTrigger == isTrigger && schemaObject.Name == name);
        SqlSchemaObject removed = objects[position];
        objects.RemoveAt(position);
        Journal.Record(() => objects.Insert(position, removed));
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
