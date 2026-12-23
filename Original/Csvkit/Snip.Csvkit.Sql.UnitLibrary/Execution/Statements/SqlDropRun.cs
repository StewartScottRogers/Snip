using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>DROP TABLE</c>, <c>DROP INDEX</c>, <c>DROP VIEW</c> and <c>DROP TRIGGER</c> (<c>lang_droptable.html</c>,
/// <c>lang_dropindex.html</c>, <c>lang_dropview.html</c>, <c>lang_droptrigger.html</c>). A table or view takes its triggers
/// along. Messages are observed, but for a trigger that could not be loaded.
/// </summary>
internal static class SqlDropRun
{
    /// <summary>Drops the object; IF EXISTS makes a missing one no error.</summary>
    internal static int Run(SqlStatementContext context, SqlDropStatement drop)
    {
        switch (drop.Kind)
        {
            case SqlDropObjectKind.Table:
                DropTable(context.Catalogue, drop);
                break;
            case SqlDropObjectKind.Index:
                DropIndex(context.Catalogue, drop);
                break;
            case SqlDropObjectKind.View:
                DropView(context.Catalogue, drop);
                break;
            default:
                DropTrigger(context.Catalogue, drop);
                break;
        }

        return 0;
    }

    private static void DropTable(SqlCatalogue catalogue, SqlDropStatement drop)
    {
        if (catalogue.FindTableOrView(drop.Name) is SqlView view)
        {
            throw new SqlException($"use DROP VIEW to delete view {view.Name}");
        }

        SqlTable? table = catalogue.FindTable(drop.Name);
        if (table is null)
        {
            RequireNoSchemaTable(drop.Name);
            Missing(drop, "table");
            return;
        }

        RequireDroppable(SqlSchemaNames.IsReserved(table.Name) ? table.Name : null);
        foreach ((string schema, SqlIndex index) in catalogue.IndexesOf(table).ToArray())
        {
            catalogue.RemoveIndex(schema, index);
        }

        SqlSequence.Forget(catalogue, table);
        catalogue.RemoveTableOrView(table);
    }

    private static void DropIndex(SqlCatalogue catalogue, SqlDropStatement drop)
    {
        if (catalogue.FindIndex(drop.Name, out string schema) is SqlIndex index)
        {
            if (index.Sql is null)
            {
                throw new SqlException("index associated with UNIQUE or PRIMARY KEY constraint cannot be dropped");
            }

            catalogue.RemoveIndex(schema, index);
            return;
        }

        Missing(drop, "index");
    }

    private static void DropView(SqlCatalogue catalogue, SqlDropStatement drop)
    {
        switch (catalogue.FindTableOrView(drop.Name))
        {
            case SqlView view:
                catalogue.RemoveTableOrView(view);
                break;
            case SqlTable table:
                throw new SqlException($"use DROP TABLE to delete table {table.Name}");
            default:
                RequireNoSchemaTable(drop.Name);
                Missing(drop, "view");
                break;
        }
    }

    // SQLite reads nothing from a file with a damaged trigger, so what to say of one is Snip's own. Even with IF EXISTS the
    // file has the trigger, and a save could not leave it out.
    private static void DropTrigger(SqlCatalogue catalogue, SqlDropStatement drop)
    {
        if (catalogue.FindTrigger(drop.Name) is SqlTrigger trigger)
        {
            catalogue.RemoveTrigger(trigger);
            return;
        }

        if (catalogue.IsUnloadedTrigger(drop.Name))
        {
            throw new SqlException($"cannot drop trigger {SqlPrintableName.Of(drop.Name.Name)}, which Snip could not load from the database file");
        }

        Missing(drop, "trigger");
    }

    private static void RequireNoSchemaTable(SqlQualifiedName name)
    {
        string? listed = SqlSchemaTables.SchemaListedBy(name);
        RequireDroppable(listed is null ? null : SqlSchemaTables.NameInMessages(listed));
    }

    private static void RequireDroppable(string? reservedName)
    {
        if (reservedName is not null)
        {
            throw new SqlException($"table {reservedName} may not be dropped");
        }
    }

    private static void Missing(SqlDropStatement drop, string kind)
    {
        if (!drop.IfExists)
        {
            throw new SqlException($"no such {kind}: {SqlCatalogue.Qualified(drop.Name)}");
        }
    }
}
