using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>CREATE TRIGGER</c> (<c>lang_createtrigger.html</c>). What its statements name need not exist yet, but a trigger outside
/// <c>temp</c> may not name another schema than its own. Messages, and the order of the checks, are observed.
/// </summary>
internal static class SqlCreateTriggerRun
{
    /// <summary>Creates the trigger; IF NOT EXISTS makes an existing one of the name no error.</summary>
    internal static int Run(SqlStatementContext context, SqlCreateTriggerStatement create)
    {
        SqlCatalogue catalogue = context.Catalogue;
        string schema = SchemaOf(catalogue, create);
        RequireOwnSchema(schema, create, [create.On]);
        SqlTableOrView? on = FindOn(catalogue, schema, create);
        SqlSchemaNames.RequireUnreserved(create.Trigger.Name);
        if (catalogue.FindTrigger(new SqlQualifiedName(schema, create.Trigger.Name)) is not null)
        {
            return create.IfNotExists ? 0 : throw new SqlException($"trigger {create.Trigger.Name} already exists");
        }

        RequireAllowedOn(on, create);
        RequireOwnSchema(schema, create, create.Named);
        catalogue.AddTrigger(new SqlTrigger(schema, create.Trigger.Name, on!, create.On.Name, "CREATE TRIGGER " + create.Definition));
        return 0;
    }

    // The table or view it is on, or null for one of SQLite's own.
    private static SqlTableOrView? FindOn(SqlCatalogue catalogue, string schema, SqlCreateTriggerStatement create)
    {
        SqlQualifiedName name = schema == SqlCatalogue.TempSchema ? create.On : create.On with { Schema = schema };
        if (catalogue.FindTableOrView(name) is SqlTableOrView on)
        {
            return SqlSchemaNames.IsReserved(on.Name) ? null : on;
        }

        return SqlSchemaTables.SchemaListedBy(create.On) is not null ? null : throw new SqlException($"no such table: {SqlCatalogue.Qualified(name)}");
    }

    // Without a schema of its own the trigger goes where its table is.
    private static string SchemaOf(SqlCatalogue catalogue, SqlCreateTriggerStatement create)
    {
        if (create.IsTemporary)
        {
            return create.Trigger.Schema is null ? SqlCatalogue.TempSchema : throw new SqlException("temporary trigger may not have qualified name");
        }

        return SqlSchemaNames.Written(catalogue, create.Trigger)
            ?? (catalogue.FindTableOrView(create.On)?.Schema ?? SqlCatalogue.MainSchema);
    }

    private static void RequireOwnSchema(string schema, SqlCreateTriggerStatement create, IEnumerable<SqlQualifiedName> names)
    {
        SqlQualifiedName? foreign = schema == SqlCatalogue.TempSchema
            ? null
            : names.FirstOrDefault(name => name.Schema is not null && !SqlNameComparer.Instance.Equals(name.Schema, schema));
        if (foreign is not null)
        {
            throw new SqlException($"trigger {create.Trigger.Name} cannot reference objects in database {foreign.Schema}");
        }
    }

    private static void RequireAllowedOn(SqlTableOrView? on, SqlCreateTriggerStatement create)
    {
        if (on is null)
        {
            throw new SqlException("cannot create trigger on system table");
        }

        bool isInsteadOf = create.Time == SqlTriggerTime.InsteadOf;
        if (isInsteadOf != on is SqlView)
        {
            string time = isInsteadOf ? "INSTEAD OF" : create.Time == SqlTriggerTime.Before ? "BEFORE" : "AFTER";
            throw new SqlException($"cannot create {time} trigger on {on.Kind}: {create.On.Name}");
        }
    }
}
