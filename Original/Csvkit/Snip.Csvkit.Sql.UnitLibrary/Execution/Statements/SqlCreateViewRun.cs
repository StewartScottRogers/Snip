using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>CREATE VIEW</c> (<c>lang_createview.html</c>). What the SELECT reads need not exist yet, and no name in it is looked
/// up; but a view outside <c>temp</c> may not name another schema than its own. Messages are observed.
/// </summary>
internal static class SqlCreateViewRun
{
    /// <summary>Creates the view; IF NOT EXISTS makes an existing table or view of the name no error.</summary>
    internal static int Run(SqlStatementContext context, SqlCreateViewStatement create)
    {
        SqlCatalogue catalogue = context.Catalogue;
        string schema = SqlSchemaNames.ForNewTable(catalogue, create.View, create.IsTemporary);
        if (SqlSchemaNames.RequireNew(catalogue, schema, create.View.Name, create.IfNotExists))
        {
            RequireOwnSchema(schema, create);
            catalogue.AddView(new SqlView(schema, create));
        }

        return 0;
    }

    private static void RequireOwnSchema(string schema, SqlCreateViewStatement create)
    {
        SqlQualifiedName? foreign = schema == SqlCatalogue.TempSchema
            ? null
            : create.References.Named.FirstOrDefault(name => name.Schema is not null && !SqlNameComparer.Instance.Equals(name.Schema, schema));
        if (foreign is not null)
        {
            throw new SqlException($"view {create.View.Name} cannot reference objects in database {foreign.Schema}");
        }
    }
}
