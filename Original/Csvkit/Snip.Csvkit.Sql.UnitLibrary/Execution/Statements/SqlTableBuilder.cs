using System.Globalization;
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

    /// <summary>
    /// The indexes of the UNIQUE and PRIMARY KEY constraints of the table <see cref="Build"/> built, for the caller to add
    /// after the table: <c>sqlite_autoindex_table_N</c>, N from 1 (<c>fileformat2.html</c> 2.6.2).
    /// </summary>
    internal List<SqlIndex> ConstraintIndexes { get; } = [];

    /// <summary>The table, with no rows and none of <see cref="ConstraintIndexes"/> added.</summary>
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

        SqlTable table = new(schema, create.Table.Name, columns, key, checks, TextOf(create));
        foreach (SqlCheckRule check in checks)
        {
            RequireValidCheck(table, check.Condition);
        }

        foreach ((SqlList<SqlIndexedColumn> terms, SqlConflictResolution? onConflict) in uniques)
        {
            AddConstraintIndex(table, SqlIndexParts.OfConstraint(table, terms), onConflict);
        }

        return table;
    }

    /// <summary>
    /// Whether a declared type makes a PRIMARY KEY column the rowid's alias: exactly INTEGER, ASCII case ignored
    /// (observed: <c>INT</c> and <c>INTEGER(5)</c> do not, <c>"INTEGER"</c> does).
    /// </summary>
    internal static bool IsIntegerType(string declaredType) => SqlAsciiCase.ToUpper(declaredType) == "INTEGER";

    private static string TextOf(SqlCreateTableStatement create)
    {
        if (create.Definition is not null)
        {
            return "CREATE TABLE " + create.Definition;
        }

        return create.Constraints.Count == 0
            ? SqlCreateTableText.Of(create.Table.Name, create.Columns)
            : throw new SqlException("table constraints without their CREATE TABLE text are not supported yet");
    }

    // Observed: constraints on the same columns under the same collations share one index, whatever their directions, and
    // the first one's directions stay. One ON CONFLICT among them holds for all; two that differ are an error.
    private void AddConstraintIndex(SqlTable table, SqlIndexPart[] parts, SqlConflictResolution? onConflict)
    {
        int position = ConstraintIndexes.FindIndex(index => HasSameTerms(index.Keys.Parts, parts));
        if (position < 0)
        {
            ConstraintIndexes.Add(ConstraintIndex(table, ConstraintIndexes.Count + 1, parts, onConflict));
            return;
        }

        SqlIndex shared = ConstraintIndexes[position];
        SqlConflictResolution? first = shared.Unique!.OnConflict;
        if (first is not null && onConflict is not null && first != onConflict)
        {
            throw new SqlException("conflicting ON CONFLICT clauses specified");
        }

        ConstraintIndexes[position] = ConstraintIndex(table, position + 1, shared.Keys.Parts, first ?? onConflict);
    }

    private SqlIndex ConstraintIndex(SqlTable table, int number, IReadOnlyList<SqlIndexPart> parts, SqlConflictResolution? onConflict)
    {
        SqlIndexKeys keys = new(context, table, parts, null);
        string name = string.Create(CultureInfo.InvariantCulture, $"sqlite_autoindex_{table.Name}_{number}");
        return new SqlIndex(name, table, null, keys, SqlIndexParts.Unique(keys, SqlIndexParts.LabelOf(table, parts, null), onConflict));
    }

    private static bool HasSameTerms(IReadOnlyList<SqlIndexPart> left, SqlIndexPart[] right) =>
        left.Select(part => (part.ColumnIndex, part.Collation)).SequenceEqual(right.Select(part => (part.ColumnIndex, part.Collation)));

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
        SqlUniqueColumnConstraint unique => AddUnique(column, SqlSortDirection.Ascending, unique.OnConflict),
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

        return AddUnique(column, primaryKey.Direction, primaryKey.OnConflict);
    }

    private SqlColumnSchema AddUnique(SqlColumnSchema column, SqlSortDirection direction, SqlConflictResolution? onConflict)
    {
        uniques.Add(([new SqlIndexedColumn(new SqlColumnExpression(null, null, column.Name, false), direction)], onConflict));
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
