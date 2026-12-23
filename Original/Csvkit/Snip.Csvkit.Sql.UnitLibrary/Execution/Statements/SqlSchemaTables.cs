using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The schema tables <c>sqlite_schema</c> and <c>sqlite_temp_schema</c>, and their older names <c>sqlite_master</c> and
/// <c>sqlite_temp_master</c> (<c>schematab.html</c>): read-only tables that list a schema's tables, indexes, views and triggers.
/// </summary>
internal static class SqlSchemaTables
{
    // The database's own schema table is on page 1, so its first object is on page 2.
    private const int FirstRootPage = 2;

    // Each name in upper case, with the schema it lists.
    private static readonly Dictionary<SqlQualifiedName, string> SchemasByName = new()
    {
        [new(null, "SQLITE_SCHEMA")] = SqlCatalogue.MainSchema,
        [new(null, "SQLITE_MASTER")] = SqlCatalogue.MainSchema,
        [new("MAIN", "SQLITE_SCHEMA")] = SqlCatalogue.MainSchema,
        [new("MAIN", "SQLITE_MASTER")] = SqlCatalogue.MainSchema,
        [new(null, "SQLITE_TEMP_SCHEMA")] = SqlCatalogue.TempSchema,
        [new(null, "SQLITE_TEMP_MASTER")] = SqlCatalogue.TempSchema,
        [new("TEMP", "SQLITE_TEMP_SCHEMA")] = SqlCatalogue.TempSchema,
        [new("TEMP", "SQLITE_TEMP_MASTER")] = SqlCatalogue.TempSchema,
        [new("TEMP", "SQLITE_SCHEMA")] = SqlCatalogue.TempSchema,
        [new("TEMP", "SQLITE_MASTER")] = SqlCatalogue.TempSchema,
    };

    private static readonly SqlTableColumn[] Columns =
    [
        new("type", SqlAffinity.Text, SqlCollations.Binary),
        new("name", SqlAffinity.Text, SqlCollations.Binary),
        new("tbl_name", SqlAffinity.Text, SqlCollations.Binary),
        new("rootpage", SqlAffinity.Integer, SqlCollations.Binary),
        new("sql", SqlAffinity.Text, SqlCollations.Binary),
    ];

    /// <summary>
    /// The schema whose schema table a name means, or null when it means none (observed: <c>temp.sqlite_master</c> is
    /// <c>temp</c>'s, <c>main.sqlite_temp_master</c> is no table).
    /// </summary>
    internal static string? SchemaListedBy(SqlQualifiedName name) =>
        SchemasByName.GetValueOrDefault(new SqlQualifiedName(name.Schema is null ? null : SqlAsciiCase.ToUpper(name.Schema), SqlAsciiCase.ToUpper(name.Name)));

    /// <summary>The name SQLite's messages give a schema's schema table, however it was written (observed).</summary>
    internal static string NameInMessages(string schema) =>
        schema == SqlCatalogue.TempSchema ? "sqlite_temp_master" : "sqlite_master";

    /// <summary>
    /// The schema table's columns and one row per object. A database in memory has no pages, so <c>rootpage</c> counts the
    /// objects from 2, which is what SQLite gives when each was created before a table outgrew a page and none was dropped.
    /// </summary>
    internal static SqlTableContents ContentsOf(IReadOnlyList<SqlSchemaObject> objects)
    {
        int nextRootPage = FirstRootPage;
        return new SqlTableContents(Columns, [.. objects.Select(schemaObject => RowOf(schemaObject, schemaObject is SqlSchemaView or SqlSchemaTrigger ? 0 : nextRootPage++))])
        {
            RowIds = objects.Select(schemaObject => schemaObject.RowId),
        };
    }

    private static SqlValue[] RowOf(SqlSchemaObject schemaObject, int rootPage) =>
    [
        SqlValue.FromText(schemaObject.Type),
        SqlValue.FromText(schemaObject.Name),
        SqlValue.FromText(schemaObject.TableName),
        SqlValue.FromInteger(rootPage),
        schemaObject.Sql is null ? SqlValue.Null : SqlValue.FromText(schemaObject.Sql),
    ];
}
