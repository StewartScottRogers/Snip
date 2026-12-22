using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary><c>CREATE TABLE</c>, from column definitions or AS SELECT (<c>lang_createtable.html</c>).</summary>
internal static class SqlCreateTableRun
{
    /// <summary>Creates the table; IF NOT EXISTS makes an existing one no error.</summary>
    internal static int Run(SqlStatementContext context, SqlCreateTableStatement create)
    {
        SqlCatalogue catalogue = context.Catalogue;
        string schema = SqlSchemaNames.ForNewTable(catalogue, create.Table, create.IsTemporary);
        string name = create.Table.Name;
        SqlSchemaNames.RequireUnreserved(name);
        if (catalogue.HasTable(schema, name))
        {
            return create.IfNotExists ? 0 : throw new SqlException($"table {name} already exists");
        }

        if (catalogue.HasIndex(schema, name))
        {
            throw new SqlException($"there is already an index named {name}");
        }

        RefuseOutsideTheSubset(create);
        if (create.AsSelect is SqlSelectStatement select)
        {
            CreateFromSelect(context, schema, name, select);
            return 0;
        }

        AddTable(catalogue, new SqlTableBuilder(context, create, schema));
        return 0;
    }

    /// <summary>
    /// The declared type CREATE TABLE AS gives a column of an expression's affinity (observed: <c>INT</c>, <c>REAL</c>,
    /// <c>NUM</c>, <c>TEXT</c>, and none for BLOB or no affinity).
    /// </summary>
    internal static string DeclaredTypeOf(SqlAffinity affinity) => affinity switch
    {
        SqlAffinity.Integer => "INT",
        SqlAffinity.Real => "REAL",
        SqlAffinity.Numeric => "NUM",
        SqlAffinity.Text => "TEXT",
        _ => string.Empty,
    };

    private static void AddTable(SqlCatalogue catalogue, SqlTableBuilder builder)
    {
        SqlTable table = builder.Build();
        catalogue.AddTable(table);
        foreach (SqlIndex index in builder.ConstraintIndexes)
        {
            catalogue.AddIndex(table.Schema, index);
        }

        // Observed: sqlite_sequence is listed after the first table that needs it and that table's indexes.
        if (table.Key.IsAutoincrement)
        {
            SqlSequence.Ensure(catalogue, table.Schema);
        }
    }

    private static void RefuseOutsideTheSubset(SqlCreateTableStatement create)
    {
        if (create.IsWithoutRowId)
        {
            throw new SqlException("WITHOUT ROWID tables are not supported yet");
        }

        if (create.IsStrict)
        {
            throw new SqlException("STRICT tables are not supported yet");
        }
    }

    // lang_createtable 2: the result's names (repeats made unique as a subquery's are, observed: "a:1"), each column
    // typed by its expression's affinity, no constraints; the rows take rowids 1, 2, ...
    private static void CreateFromSelect(SqlStatementContext context, string schema, string name, SqlSelectStatement select)
    {
        SqlSelectResult result = context.Select.Execute(select);
        string[] names = SqlColumnNames.MakeUnique(result.Columns.Select(column => column.Name));
        SqlColumnSchema[] columns = [.. result.Columns.Select((column, index) => ColumnOf(names[index], column.Affinity))];
        string sql = SqlCreateTableText.Of(name, [.. columns.Select(column => new SqlColumnDefinition(column.Name, column.DeclaredType, []))]);
        SqlTable table = new(schema, name, columns, SqlTableKey.RowIdOnly, [], sql);
        context.Catalogue.AddTable(table);
        long rowId = 0;
        foreach (IReadOnlyList<SqlValue> row in result.Rows)
        {
            SqlValue[] stored = [.. row.Select((value, index) => SqlAffinityConversion.Apply(value, columns[index].Affinity))];
            context.Catalogue.PutRow(table, ++rowId, stored);
        }
    }

    private static SqlColumnSchema ColumnOf(string name, SqlAffinity affinity)
    {
        string declaredType = DeclaredTypeOf(affinity);
        return new SqlColumnSchema(name, declaredType, SqlTypeAffinity.OfDeclaredType(declaredType), SqlCollations.Binary, null, false, null);
    }
}
