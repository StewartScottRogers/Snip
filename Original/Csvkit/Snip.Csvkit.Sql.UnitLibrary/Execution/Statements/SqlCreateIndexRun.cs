using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>CREATE [UNIQUE] INDEX</c> (<c>lang_createindex.html</c>). A UNIQUE index keeps its
/// keys and holds every later row to them; any index's entries are computed when listed. It goes in its table's schema; messages are observed.
/// </summary>
internal static class SqlCreateIndexRun
{
    /// <summary>Creates the index; IF NOT EXISTS makes an existing one no error.</summary>
    internal static int Run(SqlStatementContext context, SqlCreateIndexStatement create)
    {
        SqlCatalogue catalogue = context.Catalogue;
        string name = create.Index.Name;
        RequireNotAView(catalogue, create);
        SqlSchemaNames.RequireUnreserved(name);
        SqlTable table = FindTable(catalogue, SqlSchemaNames.Written(catalogue, create.Index), create.Table);
        if (catalogue.HasIndex(table.Schema, name))
        {
            return create.IfNotExists ? 0 : throw new SqlException($"index {name} already exists");
        }

        if (catalogue.HasTableOrView(table.Schema, name))
        {
            throw new SqlException($"there is already a table named {name}");
        }

        SqlIndexPart[] parts = SqlIndexParts.OfIndex(context, table, create.Columns);
        new SqlReferenceCheck(context.Select.Environment.Functions).Check(create.Where, new SqlTableRowScope(context, table, null, 0, null), false);
        SqlIndexKeys keys = new(context, table, parts, create.Where, isOfConstraint: false);
        RequireKeys(table, keys);
        SqlUniqueIndex? unique = create.IsUnique ? Fill(table, SqlIndexParts.Unique(keys, SqlIndexParts.LabelOf(table, parts, name), null)) : null;
        catalogue.AddIndex(table.Schema, new SqlIndex(name, table, TextOf(create), keys, unique));
        return 0;
    }

    private static string TextOf(SqlCreateIndexStatement create) => create.Definition is null
        ? throw new SqlException("CREATE INDEX without its text is not supported yet")
        : (create.IsUnique ? "CREATE UNIQUE INDEX " : "CREATE INDEX ") + create.Definition;

    // Observed: before the index's own name is looked at.
    private static void RequireNotAView(SqlCatalogue catalogue, SqlCreateIndexStatement create)
    {
        if (catalogue.FindTableOrView(new SqlQualifiedName(create.Index.Schema, create.Table)) is SqlView)
        {
            throw new SqlException("views may not be indexed");
        }
    }

    private static SqlTable FindTable(SqlCatalogue catalogue, string? schema, string table)
    {
        SqlTable? found = catalogue.FindTable(new SqlQualifiedName(schema, table));
        if (found is not null)
        {
            return SqlSchemaNames.IsReserved(found.Name) ? throw NotIndexable(found.Name) : found;
        }

        throw NoTable(catalogue, schema, table);
    }

    private static SqlException NoTable(SqlCatalogue catalogue, string? schema, string table)
    {
        if (schema == SqlCatalogue.TempSchema && IsInMain(catalogue, table))
        {
            return new SqlException($"cannot create a TEMP index on non-TEMP table \"{table}\"");
        }

        string? listed = SqlSchemaTables.SchemaListedBy(new SqlQualifiedName(schema, table));
        if (listed is not null)
        {
            return NotIndexable(SqlSchemaTables.NameInMessages(listed));
        }

        // Observed: "no such table: main.t" unqualified or in main, but "no such table: t" in temp.
        return new SqlException(schema == SqlCatalogue.TempSchema ? $"no such table: {table}" : $"no such table: main.{table}");
    }

    private static bool IsInMain(SqlCatalogue catalogue, string table)
    {
        SqlQualifiedName name = new(SqlCatalogue.MainSchema, table);
        return catalogue.FindTableOrView(name) is not null || SqlSchemaTables.SchemaListedBy(name) is not null;
    }

    private static SqlException NotIndexable(string table) => new($"table {table} may not be indexed");

    // Observed: an expression that fails for a row, or a VIRTUAL column's that does, keeps the index from being made.
    private static void RequireKeys(SqlTable table, SqlIndexKeys keys)
    {
        foreach (long rowId in table.RowIds)
        {
            keys.KeyOf(rowId, table.FindRow(rowId)!);
        }
    }

    // A UNIQUE index over rows that already repeat a key is that key's UNIQUE error (observed).
    private static SqlUniqueIndex Fill(SqlTable table, SqlUniqueIndex unique)
    {
        foreach (long rowId in table.RowIds)
        {
            SqlValue[] row = table.FindRow(rowId)!;
            if (unique.FindConflict(unique.KeyOf(rowId, row), rowId) is not null)
            {
                throw new SqlException($"UNIQUE constraint failed: {unique.Label}", PythonSqliteErrorClass.IntegrityError);
            }

            unique.Add(rowId, row);
        }

        return unique;
    }
}
