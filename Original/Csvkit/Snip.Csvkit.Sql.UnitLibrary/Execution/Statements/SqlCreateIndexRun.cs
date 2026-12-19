using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>CREATE [UNIQUE] INDEX</c> (<c>lang_createindex.html</c>). An index is kept as a name; a UNIQUE one also keeps its
/// keys and holds every later row to them. It goes in its table's schema; messages are observed.
/// </summary>
internal static class SqlCreateIndexRun
{
    /// <summary>Creates the index; IF NOT EXISTS makes an existing one no error.</summary>
    internal static int Run(SqlStatementContext context, SqlCreateIndexStatement create)
    {
        SqlCatalogue catalogue = context.Catalogue;
        string name = create.Index.Name;
        SqlSchemaNames.RequireUnreserved(name);
        SqlTable table = FindTable(catalogue, SqlSchemaNames.Written(catalogue, create.Index), create.Table);
        if (catalogue.HasIndex(table.Schema, name))
        {
            return create.IfNotExists ? 0 : throw new SqlException($"index {name} already exists");
        }

        if (catalogue.HasTable(table.Schema, name))
        {
            throw new SqlException($"there is already a table named {name}");
        }

        SqlIndexPart[] parts = SqlIndexParts.OfIndex(context, table, create.Columns);
        new SqlReferenceCheck(context.Select.Environment.Functions).Check(create.Where, new SqlTableRowScope(context, table, null, 0, null), false);
        SqlUniqueIndex? unique = create.IsUnique
            ? Fill(table, SqlIndexParts.Unique(context, table, parts, SqlIndexParts.LabelOf(table, parts, name), null, create.Where))
            : null;
        catalogue.AddIndex(table.Schema, new SqlIndex(name, table, unique));
        return 0;
    }

    private static SqlTable FindTable(SqlCatalogue catalogue, string? schema, string table)
    {
        SqlTable? found = catalogue.FindTable(new SqlQualifiedName(schema, table));
        if (found is not null)
        {
            return found;
        }

        if (schema == SqlCatalogue.TempSchema && catalogue.FindTable(new SqlQualifiedName(SqlCatalogue.MainSchema, table)) is not null)
        {
            throw new SqlException($"cannot create a TEMP index on non-TEMP table \"{table}\"");
        }

        // Observed: "no such table: main.t" unqualified or in main, but "no such table: t" in temp.
        throw new SqlException(schema == SqlCatalogue.TempSchema ? $"no such table: {table}" : $"no such table: main.{table}");
    }

    // A UNIQUE index over rows that already repeat a key is that key's UNIQUE error (observed).
    private static SqlUniqueIndex Fill(SqlTable table, SqlUniqueIndex unique)
    {
        foreach (long rowId in table.RowIds)
        {
            SqlValue[] row = table.FindRow(rowId)!;
            if (unique.FindConflict(unique.KeyOf(rowId, row), rowId) is not null)
            {
                throw new SqlException($"UNIQUE constraint failed: {unique.Label}");
            }

            unique.Add(rowId, row);
        }

        return unique;
    }
}
