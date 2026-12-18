using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// IN and NOT IN: sqlite.org <c>lang_expr.html</c> section 8 (the result matrix), <c>datatype3.html</c> sections 4.2 and
/// 7.1, SQLite 3.50.4 documentation. Rows marked observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlInEvaluatorTests
{
    [TestMethod]
    [DataRow("1 IN (1,2)", "integer:1", DisplayName = "8: found gives IN true")]
    [DataRow("3 IN (1,2)", "integer:0", DisplayName = "8: not found, no NULL: false")]
    [DataRow("3 NOT IN (1,2)", "integer:1")]
    [DataRow("3 IN (1,NULL)", "null", DisplayName = "8: not found but the right contains NULL: NULL")]
    [DataRow("3 NOT IN (1,NULL)", "null")]
    [DataRow("1 IN (NULL,1)", "integer:1", DisplayName = "8: found, even with a NULL: true")]
    [DataRow("1 NOT IN (NULL,1)", "integer:0")]
    [DataRow("NULL IN (1)", "null", DisplayName = "8: a NULL left with a non-empty right: NULL")]
    [DataRow("NULL IN ()", "integer:0", DisplayName = "8: an empty right gives IN false even for NULL")]
    [DataRow("NULL NOT IN ()", "integer:1")]
    [DataRow("'1' IN (1)", "integer:0", DisplayName = "Observed: neither side has affinity")]
    [DataRow("1.0 IN (1)", "integer:1")]
    [DataRow("'a' IN ('A' COLLATE NOCASE)", "integer:1", DisplayName = "Observed: one value compares as x = +y")]
    [DataRow("'a' IN ('A' COLLATE NOCASE, 'b')", "integer:0", DisplayName = "7.1: two or more use x's collation")]
    [DataRow("'a' COLLATE NOCASE IN ('A', 'b')", "integer:1")]
    [DataRow("1 IN (1, 'x' COLLATE foo)", "integer:1", DisplayName = "Observed: a list value's collation is never looked up")]
    [DataRow("(1,2) IN ((1,2))", "integer:1", DisplayName = "Observed: a row value in a list of rows")]
    [DataRow("(1,2) IN ((3,4),(1,2))", "integer:1")]
    [DataRow("(1,2) IN ((3,4))", "integer:0")]
    public void EvaluateList_Values_FollowsTheMatrix(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("1 IN ((1,2))")]
    public void EvaluateList_ScalarFacingRow_IsRowValueMisused(string sql)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual("row value misused", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("(1,2) IN (1, 2)", "IN(...) element has 1 term - expected 2")]
    [DataRow("(1,2) IN ((1,2,3))", "IN(...) element has 3 terms - expected 2")]
    [DataRow("(1,2,3) IN ((1,2), (1,2,3))", "IN(...) element has 2 terms - expected 3")]
    [DataRow("(1,2) IN ((1,2), 3)", "IN(...) element has 1 term - expected 2", DisplayName = "Checked before any member is compared")]
    public void EvaluateList_RowFacingAnotherSize_IsElementHasTerms(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("b IN ('5')", "integer:1", DisplayName = "4.2: a = +x, so the INTEGER column converts '5'")]
    [DataRow("b IN ('5', 99)", "integer:1")]
    [DataRow("'5' IN (b)", "integer:0", DisplayName = "4.2: a list value has no affinity even when a column")]
    [DataRow("'5' IN (b, 99)", "integer:0")]
    [DataRow("'X' IN (a)", "integer:0", DisplayName = "Observed: a lone column value's collation does not count")]
    [DataRow("'X' IN (a COLLATE NOCASE)", "integer:0", DisplayName = "Observed: nor its COLLATE, when it refers to a column")]
    [DataRow("'X' IN (+a)", "integer:0")]
    [DataRow("'X' IN (a, 'y')", "integer:0", DisplayName = "7.1: two or more use x's collation, BINARY here")]
    [DataRow("a IN ('X', 'y')", "integer:1", DisplayName = "7.1: x's column collation")]
    public void EvaluateList_Columns_FollowSectionsFourTwoAndSevenOne(string sql, string expected)
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithColumn("b", SqlValue.FromInteger(5), SqlAffinity.Integer)
            .WithColumn("a", SqlValue.FromText("x"), SqlAffinity.Text, SqlCollations.NoCase);

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("'5' IN (SELECT b)", "integer:1", DisplayName = "4.2: x IN (SELECT y) converts as x = y, y an INTEGER column")]
    [DataRow("'X' IN (SELECT a)", "integer:1", DisplayName = "7.1: and collates as x = y, y a NOCASE column")]
    [DataRow("'z' IN (SELECT a)", "integer:0")]
    [DataRow("'z' NOT IN (SELECT a)", "integer:1")]
    [DataRow("1 IN (SELECT none)", "integer:0", DisplayName = "8: an empty subquery gives IN false")]
    [DataRow("NULL NOT IN (SELECT none)", "integer:1")]
    [DataRow("3 IN (SELECT withnull)", "null")]
    public void EvaluateSelect_Rows_CompareAsEquals(string sql, string expected)
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithSubquery("b", SqlAffinity.Integer, null, SqlValue.FromInteger(5))
            .WithSubquery("a", SqlAffinity.Text, SqlCollations.NoCase, SqlValue.FromText("x"))
            .WithSubquery("none", SqlAffinity.None, null)
            .WithSubquery("withnull", SqlAffinity.None, null, SqlValue.FromInteger(1), SqlValue.Null);

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void EvaluateSelect_RowValueAgainstTwoColumns_ComparesRows()
    {
        FakeEvaluationScope scope = new();
        scope.Subqueries["pairs"] = new SqlSubqueryResult(
            [new SqlSubqueryColumn(SqlAffinity.None, null), new SqlSubqueryColumn(SqlAffinity.None, null)],
            [[SqlValue.FromInteger(1), SqlValue.FromInteger(2)]]);

        string found = Describe("(1,2) IN (SELECT pairs)", scope);
        string missing = Describe("(1,3) IN (SELECT pairs)", scope);
        string unknown = Describe("(1,NULL) IN (SELECT pairs)", scope);

        Assert.AreEqual("integer:1", found, "Observed: (1,2) IN (SELECT 1, 2) is 1.");
        Assert.AreEqual("integer:0", missing);
        Assert.AreEqual("null", unknown);
    }

    [TestMethod]
    public void EvaluateSelect_ColumnCountNotTheLeftSize_IsSubSelectReturnsColumns()
    {
        FakeEvaluationScope scope = new();
        scope.Subqueries["pairs"] = new SqlSubqueryResult(
            [new SqlSubqueryColumn(SqlAffinity.None, null), new SqlSubqueryColumn(SqlAffinity.None, null)],
            []);

        string message = ErrorOf("1 IN (SELECT pairs)", scope);

        Assert.AreEqual("sub-select returns 2 columns - expected 1", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("2 IN t", "integer:1", DisplayName = "8: a table on the right reads as (SELECT * FROM t)")]
    [DataRow("3 IN t", "integer:0")]
    [DataRow("3 NOT IN t", "integer:1")]
    [DataRow("2 IN f(1)", "integer:1", DisplayName = "8: so does a table-valued function")]
    public void EvaluateTable_Table_ReadsItsRows(string sql, string expected)
    {
        FakeEvaluationScope scope = new();
        SqlSubqueryResult rows = new([new SqlSubqueryColumn(SqlAffinity.Integer, null)], [[SqlValue.FromInteger(1)], [SqlValue.FromInteger(2)]]);
        scope.Tables["t"] = rows;
        scope.Tables["f"] = rows;

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }
}
