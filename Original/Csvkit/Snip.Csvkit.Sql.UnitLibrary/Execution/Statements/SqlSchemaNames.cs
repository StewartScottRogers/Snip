using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>The checks SQLite makes on a new table's or index's name and schema (observed from the 3.50.4 shell).</summary>
internal static class SqlSchemaNames
{
    /// <summary>
    /// The schema a new table goes in: the one written (<c>unknown database x</c> for another), else <c>temp</c> for
    /// <c>CREATE TEMP</c>, else <c>main</c>; a TEMP table written in <c>main</c> is
    /// <c>temporary table name must be unqualified</c>.
    /// </summary>
    internal static string ForNewTable(SqlCatalogue catalogue, SqlQualifiedName name, bool isTemporary)
    {
        string schema = Written(catalogue, name) ?? (isTemporary ? SqlCatalogue.TempSchema : SqlCatalogue.MainSchema);
        return isTemporary && schema != SqlCatalogue.TempSchema
            ? throw new SqlException("temporary table name must be unqualified")
            : schema;
    }

    /// <summary>The schema written before a name, as <c>main</c> or <c>temp</c>; null when none was; <c>unknown database x</c>.</summary>
    internal static string? Written(SqlCatalogue catalogue, SqlQualifiedName name)
    {
        if (name.Schema is null)
        {
            return null;
        }

        if (!catalogue.IsSchema(name.Schema))
        {
            throw new SqlException($"unknown database {name.Schema}");
        }

        return SqlNameComparer.Instance.Equals(name.Schema, SqlCatalogue.TempSchema) ? SqlCatalogue.TempSchema : SqlCatalogue.MainSchema;
    }

    /// <summary><c>object name reserved for internal use: name</c> for a new table or index whose name starts <c>sqlite_</c>.</summary>
    internal static void RequireUnreserved(string name)
    {
        if (IsReserved(name))
        {
            throw new SqlException($"object name reserved for internal use: {name}");
        }
    }

    /// <summary>
    /// Holds a new table's or view's name to what may be created: not reserved, and no other object's in the schema.
    /// </summary>
    /// <returns>False when a table or view has the name and IF NOT EXISTS makes that no error (observed: whichever it is).</returns>
    internal static bool RequireNew(SqlCatalogue catalogue, string schema, string name, bool ifNotExists)
    {
        RequireUnreserved(name);
        if (catalogue.FindTableOrView(new SqlQualifiedName(schema, name)) is SqlTableOrView existing)
        {
            return ifNotExists ? false : throw new SqlException($"{existing.Kind} {name} already exists");
        }

        return catalogue.HasIndex(schema, name) ? throw new SqlException($"there is already an index named {name}") : true;
    }

    /// <summary>Whether a name starts <c>sqlite_</c>, ASCII case ignored.</summary>
    internal static bool IsReserved(string name) =>
        name.Length >= 7 && SqlNameComparer.Instance.Equals(name[..7], "sqlite_");
}
