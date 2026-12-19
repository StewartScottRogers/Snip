using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Parsing.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Builds a table from <c>CREATE TABLE</c>'s column definitions and table constraints, raising the errors SQLite raises
/// while it builds the schema (<c>lang_createtable.html</c>; messages observed). Foreign keys are parsed and not enforced,
/// as CPython leaves <c>PRAGMA foreign_keys</c> off (<c>foreignkeys.html</c> 2).
/// </summary>
internal sealed class SqlTableBuilder(SqlStatementContext context, SqlCreateTableStatement create, string schema)
{
    private readonly List<SqlColumnSchema> columns = [];
    private readonly List<SqlCheckRule> checks = [];
    private readonly List<(SqlList<SqlIndexedColumn> Columns, SqlConflictResolution? OnConflict)> uniques = [];
    private SqlTableKey key = SqlTableKey.RowIdOnly;
    private bool hasPrimaryKey;

    /// <summary>The table, with its unique constraints' keys and no rows.</summary>
    internal SqlTable Build()
    {
        foreach (SqlColumnDefinition definition in create.Columns)
        {
            AddColumn(definition);
        }

        foreach (SqlTableConstraint constraint in create.Constraints)
        {
            AddTableConstraint(constraint);
        }

        SqlTable table = new(schema, create.Table.Name, columns, key, checks);
        foreach (SqlCheckRule check in checks)
        {
            RequireValidCheck(table, check.Condition);
        }

        foreach ((SqlList<SqlIndexedColumn> terms, SqlConflictResolution? onConflict) in uniques)
        {
            SqlIndexPart[] parts = SqlIndexParts.OfConstraint(table, terms);
            table.UniqueIndexes.Add(SqlIndexParts.Unique(context, table, parts, SqlIndexParts.LabelOf(table, parts, null), onConflict, null));
        }

        return table;
    }

    /// <summary>
    /// Whether a declared type makes a PRIMARY KEY column the rowid's alias: exactly INTEGER, ASCII case ignored
    /// (observed: <c>INT</c> and <c>INTEGER(5)</c> do not, <c>"INTEGER"</c> does).
    /// </summary>
    internal static bool IsIntegerType(string declaredType) => SqlAsciiCase.ToUpper(declaredType) == "INTEGER";

    private static SqlIndexedColumn Term(string column) =>
        new(new SqlColumnExpression(null, null, column, false), SqlSortDirection.Ascending);

    private void AddColumn(SqlColumnDefinition definition)
    {
        if (columns.Exists(column => SqlNameComparer.Instance.Equals(column.Name, definition.Name)))
        {
            throw new SqlException($"duplicate column name: {definition.Name}");
        }

        string declaredType = SqlDeclaredType.Of(definition.TypeName);
        SqlColumnSchema column = new(definition.Name, declaredType, SqlTypeAffinity.OfDeclaredType(declaredType), SqlCollations.Binary, null, false, null);
        foreach (SqlColumnConstraint constraint in definition.Constraints)
        {
            column = Apply(column, constraint);
        }

        columns.Add(column);
    }

    private SqlColumnSchema Apply(SqlColumnSchema column, SqlColumnConstraint constraint) => constraint switch
    {
        SqlPrimaryKeyColumnConstraint primaryKey => AddPrimaryKey(column, primaryKey),
        SqlUniqueColumnConstraint unique => AddUnique(column, unique.OnConflict),
        SqlCheckColumnConstraint check => AddCheck(column, new SqlCheckRule(check.Name ?? check.Text, check.Condition)),
        _ => ApplyValueConstraint(column, constraint),
    };

    private static SqlColumnSchema ApplyValueConstraint(SqlColumnSchema column, SqlColumnConstraint constraint) => constraint switch
    {
        SqlNotNullColumnConstraint notNull => column with { IsNotNull = true, NotNullConflict = notNull.OnConflict },
        SqlDefaultColumnConstraint value => WithDefault(column, value.Value),
        SqlCollateColumnConstraint collate => column with { Collation = SqlCollations.Find(collate.Collation) },
        SqlGeneratedColumnConstraint => throw new SqlException("generated columns are not supported yet"),
        _ => column,
    };

    private SqlColumnSchema AddPrimaryKey(SqlColumnSchema column, SqlPrimaryKeyColumnConstraint primaryKey)
    {
        RequireFirstPrimaryKey();

        // lang_createtable 3.5: "INTEGER PRIMARY KEY DESC" on a column is not an alias; on the table it is (observed).
        if (IsIntegerType(column.DeclaredType) && primaryKey.Direction == SqlSortDirection.Ascending)
        {
            key = new SqlTableKey(columns.Count, primaryKey.OnConflict, primaryKey.IsAutoincrement);
            return column;
        }

        if (primaryKey.IsAutoincrement)
        {
            throw new SqlException("AUTOINCREMENT is only allowed on an INTEGER PRIMARY KEY");
        }

        return AddUnique(column, primaryKey.OnConflict);
    }

    private SqlColumnSchema AddUnique(SqlColumnSchema column, SqlConflictResolution? onConflict)
    {
        uniques.Add(([Term(column.Name)], onConflict));
        return column;
    }

    private static SqlColumnSchema WithDefault(SqlColumnSchema column, SqlExpression value)
    {
        SqlExpressionRules.RequireConstantDefault(value, column.Name);
        return column with { Default = value };
    }

    private SqlColumnSchema AddCheck(SqlColumnSchema column, SqlCheckRule check)
    {
        checks.Add(check);
        return column;
    }

    private void AddTableConstraint(SqlTableConstraint constraint)
    {
        switch (constraint)
        {
            case SqlPrimaryKeyTableConstraint primaryKey:
                AddTablePrimaryKey(primaryKey);
                break;
            case SqlUniqueTableConstraint unique:
                uniques.Add((unique.Columns, unique.OnConflict));
                break;
            case SqlCheckTableConstraint check:
                checks.Add(new SqlCheckRule(check.Name ?? check.Text, check.Condition));
                break;
        }
    }

    private void AddTablePrimaryKey(SqlPrimaryKeyTableConstraint primaryKey)
    {
        RequireFirstPrimaryKey();
        int alias = primaryKey.Columns.Count == 1 ? AliasCandidate(primaryKey.Columns[0].Expression) : -1;
        if (alias >= 0)
        {
            key = new SqlTableKey(alias, primaryKey.OnConflict, false);
            return;
        }

        uniques.Add((primaryKey.Columns, primaryKey.OnConflict));
    }

    private int AliasCandidate(SqlExpression term)
    {
        (SqlExpression expression, _) = SqlExpressionRules.WithoutCollate(term);
        int column = expression is SqlColumnExpression { Schema: null, Table: null } name
            ? columns.FindIndex(candidate => SqlNameComparer.Instance.Equals(candidate.Name, name.Name))
            : -1;
        return column >= 0 && IsIntegerType(columns[column].DeclaredType) ? column : -1;
    }

    private void RequireFirstPrimaryKey()
    {
        if (hasPrimaryKey)
        {
            throw new SqlException($"table \"{create.Table.Name}\" has more than one primary key");
        }

        hasPrimaryKey = true;
    }

    private void RequireValidCheck(SqlTable table, SqlExpression condition)
    {
        if (SqlExpressionRules.HasSubquery(condition))
        {
            throw new SqlException("subqueries prohibited in CHECK constraints");
        }

        if (SqlExpressionRules.HasParameter(condition))
        {
            throw new SqlException("parameters prohibited in CHECK constraints");
        }

        new SqlReferenceCheck(context.Select.Environment.Functions).Check(condition, new SqlTableRowScope(context, table, null, 0, null), false);
    }
}
