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
    private readonly List<(SqlList<SqlIndexedColumn> Columns, SqlConflictResolution? OnConflict, bool IsPrimaryKey)> uniques = [];
    private SqlTableKey key = SqlTableKey.RowIdOnly;
    private SqlSortDirection keyDirection;
    private int? columnWithPrimaryKey;
    private bool hasPrimaryKey;

    /// <summary>
    /// The indexes of the UNIQUE and PRIMARY KEY constraints of the table <see cref="Build"/> built, for the caller to add
    /// after the table: <c>sqlite_autoindex_table_N</c>, N from 1 (<c>fileformat2.html</c> 2.6.2). One of them is a WITHOUT ROWID
    /// table's PRIMARY KEY (<see cref="SqlIndex.IsItsTable"/>).
    /// </summary>
    internal List<SqlIndex> ConstraintIndexes { get; } = [];

    /// <summary>The table, with no rows and none of <see cref="ConstraintIndexes"/> added.</summary>
    internal SqlTable Build()
    {
        AddDefinitions();
        bool isAutoincrement = key.IsAutoincrement;
        if (create.IsWithoutRowId)
        {
            MakeOrdinaryKey();
        }

        SqlTable table = new(schema, create.Table.Name, columns, key, checks, TextOf(create));
        SqlIndex? primaryKey = AddConstraintIndexes(table);

        // Observed: the constraints' columns are looked up first, then a STRICT table's types checked, then the CHECKs.
        if (create.IsStrict)
        {
            RequireStrictTypes();
        }

        if (create.IsWithoutRowId)
        {
            table.PrimaryKey = PrimaryKeyOf(primaryKey, isAutoincrement);
        }

        SqlGeneratedColumnRules.RequireAnOrdinaryColumn(columns);
        foreach (SqlCheckRule check in checks)
        {
            RequireValidCheck(table, check.Condition);
        }

        table.Generated = SqlGeneratedColumnRules.ColumnsOf(context, table);
        return table;
    }

    /// <summary>
    /// Whether a declared type makes a PRIMARY KEY column the rowid's alias: exactly INTEGER, ASCII case ignored
    /// (observed: <c>INT</c> and <c>INTEGER(5)</c> do not, <c>"INTEGER"</c> does).
    /// </summary>
    internal static bool IsIntegerType(string declaredType) => SqlAsciiCase.ToUpper(declaredType) == "INTEGER";

    private void AddDefinitions()
    {
        foreach (SqlColumnDefinition definition in create.Columns)
        {
            AddColumn(definition);
        }

        foreach (SqlTableConstraint constraint in create.Constraints)
        {
            AddTableConstraint(constraint);
        }
    }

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

    // withoutrowid.html 2: INTEGER PRIMARY KEY is a key like any other there. Observed: its index is made after every
    // constraint's, whose numbers and order of checking show it, and has the column's collation whatever COLLATE it names.
    private void MakeOrdinaryKey()
    {
        if (key.AliasColumn is int column)
        {
            uniques.Add(([new SqlIndexedColumn(new SqlColumnExpression(null, null, columns[column].Name, false), keyDirection)], key.OnConflict, true));
            key = SqlTableKey.RowIdOnly;
        }
    }

    // Observed: both errors come after a STRICT table's types and before the CHECKs.
    private SqlPrimaryKey PrimaryKeyOf(SqlIndex? index, bool isAutoincrement)
    {
        if (isAutoincrement)
        {
            throw new SqlException("AUTOINCREMENT not allowed on WITHOUT ROWID tables");
        }

        return new SqlPrimaryKey(index ?? throw new SqlException($"PRIMARY KEY missing on table {create.Table.Name}"));
    }

    // Returns the PRIMARY KEY's index, if it has one.
    private SqlIndex? AddConstraintIndexes(SqlTable table)
    {
        int? primaryKey = null;
        foreach ((SqlList<SqlIndexedColumn> terms, SqlConflictResolution? onConflict, bool isPrimaryKey) in uniques)
        {
            SqlIndexPart[] parts = SqlIndexParts.OfConstraint(table, terms);
            int position = AddConstraintIndex(table, parts, onConflict);
            if (isPrimaryKey)
            {
                primaryKey = position;
                RequireKeyValues(parts);
            }
        }

        return primaryKey is int found ? WithoutRepeats(table, found) : null;
    }

    // Observed: a repeated column is dropped only once the constraints have been compared, so UNIQUE (a, b) is another index
    // than PRIMARY KEY (a, b, a).
    private SqlIndex WithoutRepeats(SqlTable table, int position)
    {
        SqlIndex index = ConstraintIndexes[position];
        return create.IsWithoutRowId
            ? ConstraintIndexes[position] = ConstraintIndex(table, position + 1, SqlPrimaryKey.WithoutRepeats(index.Keys.Parts), index.Unique!.OnConflict)
            : index;
    }

    // stricttables.html 2 and withoutrowid.html 2: the PRIMARY KEY's columns are NOT NULL. Observed: the PRIMARY KEY's own ON
    // CONFLICT does not hold for that, a NOT NULL's does.
    private void RequireKeyValues(SqlIndexPart[] primaryKey)
    {
        if (create.IsStrict || create.IsWithoutRowId)
        {
            RequireValues(primaryKey);
        }
    }

    private void RequireValues(SqlIndexPart[] primaryKey)
    {
        foreach (int column in primaryKey.Select(part => part.ColumnIndex!.Value))
        {
            columns[column] = columns[column] with { IsNotNull = true };
        }
    }

    // Observed: missing datatype for t.a; unknown datatype for t.a: "VARCHAR", the type as SQLite keeps it. Quotes around
    // nothing are a type too.
    private void RequireStrictTypes()
    {
        int untyped = columns.FindIndex(column => column.StrictType is null);
        if (untyped >= 0)
        {
            string name = $"{create.Table.Name}.{columns[untyped].Name}";
            throw new SqlException(create.Columns[untyped].TypeName.Length == 0
                ? $"missing datatype for {name}"
                : $"unknown datatype for {name}: \"{columns[untyped].DeclaredType}\"");
        }
    }

    // Observed: constraints on the same columns under the same collations share one index, whatever their directions, and
    // the first one's directions stay. One ON CONFLICT among them holds for all; two that differ are an error.
    private int AddConstraintIndex(SqlTable table, SqlIndexPart[] parts, SqlConflictResolution? onConflict)
    {
        int position = ConstraintIndexes.FindIndex(index => HasSameTerms(index.Keys.Parts, parts));
        if (position < 0)
        {
            ConstraintIndexes.Add(ConstraintIndex(table, ConstraintIndexes.Count + 1, parts, onConflict));
            return ConstraintIndexes.Count - 1;
        }

        SqlIndex shared = ConstraintIndexes[position];
        SqlConflictResolution? first = shared.Unique!.OnConflict;
        if (first is not null && onConflict is not null && first != onConflict)
        {
            throw new SqlException("conflicting ON CONFLICT clauses specified");
        }

        ConstraintIndexes[position] = ConstraintIndex(table, position + 1, shared.Keys.Parts, first ?? onConflict);
        return position;
    }

    private SqlIndex ConstraintIndex(SqlTable table, int number, IReadOnlyList<SqlIndexPart> parts, SqlConflictResolution? onConflict)
    {
        SqlIndexKeys keys = new(context, table, parts, null, isOfConstraint: true);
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
        SqlStrictType? strictType = create.IsStrict ? SqlStrictType.Find(declaredType) : null;
        SqlAffinity affinity = strictType?.Affinity ?? SqlTypeAffinity.OfDeclaredType(declaredType);
        SqlColumnSchema column = new(definition.Name, declaredType, affinity, SqlCollations.Binary, null, false, null) { StrictType = strictType };
        foreach (SqlColumnConstraint constraint in definition.Constraints)
        {
            column = Apply(column, constraint);
        }

        columns.Add(column);
    }

    private SqlColumnSchema Apply(SqlColumnSchema column, SqlColumnConstraint constraint) => constraint switch
    {
        SqlPrimaryKeyColumnConstraint primaryKey => AddPrimaryKey(column, primaryKey),
        SqlUniqueColumnConstraint unique => AddUnique(column, SqlSortDirection.Ascending, unique.OnConflict, false),
        SqlCheckColumnConstraint check => AddCheck(column, new SqlCheckRule(check.Name ?? check.Text, check.Condition)),
        SqlGeneratedColumnConstraint generated => SqlGeneratedColumnRules.Generate(column, generated, columnWithPrimaryKey == columns.Count),
        _ => ApplyValueConstraint(column, constraint),
    };

    private static SqlColumnSchema ApplyValueConstraint(SqlColumnSchema column, SqlColumnConstraint constraint) => constraint switch
    {
        SqlNotNullColumnConstraint notNull => column with { IsNotNull = true, NotNullConflict = notNull.OnConflict },
        SqlDefaultColumnConstraint value => WithDefault(column, value.Value),
        SqlCollateColumnConstraint collate => column with { Collation = SqlCollations.Find(collate.Collation) },
        _ => column,
    };

    private SqlColumnSchema AddPrimaryKey(SqlColumnSchema column, SqlPrimaryKeyColumnConstraint primaryKey)
    {
        RequireFirstPrimaryKey();
        SqlGeneratedColumnRules.RequireNoPrimaryKey(column);
        columnWithPrimaryKey = columns.Count;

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

        return AddUnique(column, primaryKey.Direction, primaryKey.OnConflict, true);
    }

    private SqlColumnSchema AddUnique(SqlColumnSchema column, SqlSortDirection direction, SqlConflictResolution? onConflict, bool isPrimaryKey)
    {
        uniques.Add(([new SqlIndexedColumn(new SqlColumnExpression(null, null, column.Name, false), direction)], onConflict, isPrimaryKey));
        return column;
    }

    private static SqlColumnSchema WithDefault(SqlColumnSchema column, SqlExpression value)
    {
        SqlExpressionRules.RequireConstantDefault(value, column.Name);
        SqlGeneratedColumnRules.RequireNoDefault(column);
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
                uniques.Add((unique.Columns, unique.OnConflict, false));
                break;
            case SqlCheckTableConstraint check:
                checks.Add(new SqlCheckRule(check.Name ?? check.Text, check.Condition));
                break;
        }
    }

    private void AddTablePrimaryKey(SqlPrimaryKeyTableConstraint primaryKey)
    {
        RequireFirstPrimaryKey();
        SqlColumnSchema[] named = [.. primaryKey.Columns.Select(term => ColumnNamed(term.Expression)).OfType<SqlColumnSchema>()];
        Array.ForEach(named, SqlGeneratedColumnRules.RequireNoPrimaryKey);
        if (primaryKey.Columns.Count == 1 && named is [SqlColumnSchema only] && IsIntegerType(only.DeclaredType))
        {
            key = new SqlTableKey(columns.IndexOf(only), primaryKey.OnConflict, false);
            keyDirection = primaryKey.Columns[0].Direction;
            return;
        }

        uniques.Add((primaryKey.Columns, primaryKey.OnConflict, true));
    }

    // The column a term of the table's PRIMARY KEY is, or null.
    private SqlColumnSchema? ColumnNamed(SqlExpression term)
    {
        (SqlExpression expression, _) = SqlExpressionRules.WithoutCollate(term);
        return expression is SqlColumnExpression { Schema: null, Table: null } name
            ? columns.Find(candidate => SqlNameComparer.Instance.Equals(candidate.Name, name.Name))
            : null;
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
