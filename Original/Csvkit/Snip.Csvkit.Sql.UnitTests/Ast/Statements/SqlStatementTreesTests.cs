using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Ast.Statements;

/// <summary>
/// The statement records the statement parsers build. Each is a value: two built from equal parts are equal, so a
/// parser's tree is compared with an expected one by <c>Assert.AreEqual</c>.
/// </summary>
[TestClass]
public sealed class SqlStatementTreesTests
{
    private static readonly SqlColumnExpression ColumnA = new(null, null, "a", false);

    private static readonly SqlLiteralExpression One = new(SqlLiteralKind.Integer, "1");

    [TestMethod]
    public void Select_EveryClause_ComparesByValue()
    {
        Assert.AreEqual(BuildSelect(), BuildSelect());
        Assert.AreNotEqual(BuildSelect(), BuildSelect() with { Limit = null });
    }

    [TestMethod]
    public void CreateTable_EveryConstraint_ComparesByValue()
    {
        Assert.AreEqual(BuildCreateTable(), BuildCreateTable());
        Assert.AreNotEqual(BuildCreateTable(), BuildCreateTable() with { IsStrict = true });
    }

    [TestMethod]
    public void ChangesAndSchema_EveryStatement_ComparesByValue()
    {
        CollectionAssert.AreEqual(BuildOtherStatements(), BuildOtherStatements());
    }

    [TestMethod]
    public void Constraints_Names_AreKeptOnTheBase()
    {
        SqlColumnConstraint column = new SqlCollateColumnConstraint("c", "nocase");
        SqlTableConstraint table = new SqlCheckTableConstraint("t", One, "1");

        Assert.AreEqual("c", column.Name);
        Assert.AreEqual("t", table.Name);
    }

    private static SqlSelectStatement BuildSelect()
    {
        SqlSelectStatement inner = new([], new SqlValuesBody([[One, ColumnA], [One, One]]), [], null, null);
        SqlCommonTableExpression cte = new("c", ["x"], SqlMaterialization.Materialized, inner);
        SqlTableSource from = new SqlJoinSource(
            new SqlJoinSource(new SqlTableReference(new SqlQualifiedName("main", "t"), "u"), SqlJoinKind.Left, true, new SqlSubquerySource(inner, "s"), ColumnA, []),
            SqlJoinKind.Comma,
            false,
            new SqlTableFunctionSource(new SqlQualifiedName(null, "json_each"), [One], null),
            null,
            ["a"]);
        SqlSelectCore core = new(true, [new SqlStarResultColumn("t"), new SqlExpressionResultColumn(ColumnA, "b", "a")], from, ColumnA, [ColumnA], One);
        SqlSelectBody body = new SqlCompoundSelect(core, SqlCompoundOperator.UnionAll, inner.Body);
        return new SqlSelectStatement([cte], body, [new SqlOrderingTerm(ColumnA, SqlSortDirection.Descending, SqlNullsOrder.Last)], One, One);
    }

    private static SqlCreateTableStatement BuildCreateTable()
    {
        SqlForeignKeyReference parent = new("p", ["id"]);
        SqlColumnDefinition column = new(
            "a",
            "INTEGER",
            [
                new SqlPrimaryKeyColumnConstraint(null, SqlSortDirection.Ascending, SqlConflictResolution.Replace, true),
                new SqlNotNullColumnConstraint("nn", SqlConflictResolution.Ignore),
                new SqlUniqueColumnConstraint(null, null),
                new SqlCheckColumnConstraint(null, ColumnA, "a"),
                new SqlDefaultColumnConstraint(null, One),
                new SqlCollateColumnConstraint(null, "nocase"),
                new SqlReferencesColumnConstraint(null, parent),
                new SqlGeneratedColumnConstraint(null, One, true),
            ]);
        SqlIndexedColumn key = new(ColumnA, SqlSortDirection.Descending);
        SqlTableConstraint[] constraints =
        [
            new SqlPrimaryKeyTableConstraint("pk", [key], SqlConflictResolution.Abort),
            new SqlUniqueTableConstraint(null, [key], null),
            new SqlCheckTableConstraint(null, ColumnA, "a"),
            new SqlForeignKeyTableConstraint(null, ["a"], parent),
        ];
        return new SqlCreateTableStatement(true, true, new SqlQualifiedName(null, "t"), [column], [.. constraints], null, true, false);
    }

    private static SqlStatement[] BuildOtherStatements()
    {
        SqlAssignment assignment = new(["a", "b"], new SqlRowValueExpression([One, One]));
        SqlUpsertClause upsert = new([new SqlIndexedColumn(ColumnA, SqlSortDirection.Ascending)], ColumnA, [assignment], ColumnA);
        SqlQualifiedName table = new(null, "t");
        return
        [
            new SqlCreateIndexStatement(true, false, new SqlQualifiedName("main", "i"), "t", [new SqlIndexedColumn(ColumnA, SqlSortDirection.Ascending)], ColumnA),
            new SqlInsertStatement([], SqlConflictResolution.Fail, table, "x", ["a"], null, [upsert], [new SqlStarResultColumn(null)]),
            new SqlUpdateStatement([], SqlConflictResolution.Rollback, table, null, [assignment], new SqlTableReference(table, null), ColumnA, []),
            new SqlDeleteStatement([], table, null, ColumnA, []),
            new SqlDropStatement(SqlDropObjectKind.Trigger, true, table),
            new SqlCreateTriggerStatement(false, true, table, SqlTriggerTime.After, SqlTriggerEvent.Update, ["a"], table, new SqlRaiseExpression(SqlConflictResolution.Fail, One), [new SqlDeleteStatement([], table, null, null, [])], "t", [table]),
            new SqlBeginStatement(SqlTransactionKind.Exclusive),
            new SqlCommitStatement(),
            new SqlRollbackStatement("s"),
            new SqlSavepointStatement("s"),
            new SqlReleaseStatement("s"),
        ];
    }
}
