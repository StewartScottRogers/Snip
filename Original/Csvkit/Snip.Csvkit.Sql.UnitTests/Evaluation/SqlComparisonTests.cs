using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// The comparison operators: sqlite.org <c>datatype3.html</c> section 4 ("Comparison Expressions") and section 7.1
/// (collation), <c>rowvalue.html</c> section 2.1, SQLite 3.50.4 documentation. The row <c>t</c> of section 4.3's example
/// holds a TEXT column a, a NUMERIC column b, a BLOB column c and an untyped column d; rows marked observed come from the
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlComparisonTests
{
    private static FakeEvaluationScope SectionFourThreeRow() => new FakeEvaluationScope()
        .WithColumn("a", SqlValue.FromText("500"), SqlAffinity.Text)
        .WithColumn("b", SqlValue.FromInteger(500), SqlAffinity.Numeric)
        .WithColumn("c", SqlValue.FromText("500"), SqlAffinity.Blob)
        .WithColumn("d", SqlValue.FromInteger(500), SqlAffinity.Blob);

    [TestMethod]
    [DataRow("a < 40", "integer:0", DisplayName = "4.3: text affinity turns 40 into '40'")]
    [DataRow("a < 60", "integer:1")]
    [DataRow("a < 600", "integer:1")]
    [DataRow("b < 40", "integer:0", DisplayName = "4.3: numeric affinity compares numerically")]
    [DataRow("b < '60'", "integer:0", DisplayName = "4.3: numeric affinity turns '60' into 60")]
    [DataRow("b < '600'", "integer:1")]
    [DataRow("c < 40", "integer:0", DisplayName = "4.3: no affinity, and INTEGER is less than TEXT")]
    [DataRow("c < '60'", "integer:1", DisplayName = "4.3: two TEXT values compare as text")]
    [DataRow("d < '40'", "integer:1", DisplayName = "4.3: no conversion, and INTEGER is less than TEXT")]
    [DataRow("d < 600", "integer:1")]
    [DataRow("'500' = b", "integer:1", DisplayName = "4.2: affinity applies whichever side the column is on")]
    [DataRow("+b = '500'", "integer:0", DisplayName = "3.2: unary + leaves no affinity")]
    [DataRow("CAST(d AS TEXT) = '500'", "integer:1", DisplayName = "3.2: a CAST has its type's affinity")]
    [DataRow("(b COLLATE NOCASE) = '500'", "integer:1", DisplayName = "3.2: COLLATE keeps its operand's affinity")]
    public void Apply_SectionFourThreeExample_AppliesAffinity(string sql, string expected)
    {
        string value = Describe(sql, SectionFourThreeRow());

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("1 = 1.0", "integer:1")]
    [DataRow("'1' = 1", "integer:0", DisplayName = "4.2: no affinity on either side, so no conversion")]
    [DataRow("1 < 'a'", "integer:1", DisplayName = "4.1: numbers sort before text")]
    [DataRow("'a' < x'00'", "integer:1", DisplayName = "4.1: text sorts before BLOBs")]
    [DataRow("NULL = NULL", "null", DisplayName = "lang_expr 2: NULL operands give NULL")]
    [DataRow("1 <> NULL", "null")]
    [DataRow("2 <> 3", "integer:1")]
    [DataRow("2 <= 2", "integer:1")]
    [DataRow("3 > 2", "integer:1")]
    [DataRow("2 >= 3", "integer:0")]
    public void Apply_Literals_ComparesInSortOrder(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("a = 'X'", "integer:1", DisplayName = "7.1: a column's collation applies")]
    [DataRow("+a = 'X'", "integer:1", DisplayName = "7.1: a column under unary + is still a column")]
    [DataRow("CAST(a AS TEXT) = 'X'", "integer:1", DisplayName = "7.1: a column under CAST is still a column")]
    [DataRow("c = a", "integer:0", DisplayName = "7.1: the left column's collation first (BINARY here)")]
    [DataRow("a = c", "integer:0", DisplayName = "Observed: NOCASE 'x' and 'Y' still differ")]
    [DataRow("'X' = a", "integer:1", DisplayName = "7.1: the right column's collation when the left is no column")]
    [DataRow("'a' = 'A' COLLATE NOCASE", "integer:1", DisplayName = "7.1: an explicit COLLATE on either operand")]
    [DataRow("'a' COLLATE NOCASE = 'A'", "integer:1")]
    [DataRow("'a' COLLATE BINARY = a", "integer:0", DisplayName = "7.1: an explicit collation beats a column's")]
    [DataRow("('a' COLLATE BINARY) = ('A' COLLATE NOCASE)", "integer:0", DisplayName = "7.1: the left explicit collation first")]
    [DataRow("lower('A' COLLATE NOCASE)||'' = 'A'", "integer:1", DisplayName = "7.1: a COLLATE anywhere in an operand counts")]
    [DataRow("'a' = ('A' COLLATE RTRIM) COLLATE NOCASE", "integer:1", DisplayName = "Observed: of two nested COLLATEs the outer one")]
    [DataRow("'a ' = 'a' COLLATE RTRIM", "integer:1")]
    public void Apply_Collation_FollowsSectionSevenOne(string sql, string expected)
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithColumn("a", SqlValue.FromText("x"), SqlAffinity.Text, SqlCollations.NoCase)
            .WithColumn("c", SqlValue.FromText("Y"), SqlAffinity.Blob);

        string value = Describe(sql, scope, CallableFunctions.LowerOnly());

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void Apply_UnknownExplicitCollation_IsNoSuchCollationSequence()
    {
        string message = ErrorOf("'a' < 'b' COLLATE foo");

        Assert.AreEqual("no such collation sequence: foo", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    public void Evaluate_UnknownCollationNotCompared_IsNoError()
    {
        string value = Describe("1 COLLATE foo");

        Assert.AreEqual("integer:1", value, "Observed, sqlite3 3.50.4: the name is only looked up by a comparison.");
    }

    [TestMethod]
    [DataRow("(1,2) = (1,2)", "integer:1", DisplayName = "rowvalue 2.1: equal when every item is")]
    [DataRow("(1,2) < (1,3)", "integer:1", DisplayName = "rowvalue 2.1: ordered by the first unequal item")]
    [DataRow("(2,0) > (1,9)", "integer:1")]
    [DataRow("(1,2) <= (1,2)", "integer:1")]
    [DataRow("(1,NULL) = (1,2)", "null", DisplayName = "Observed: an unknown item with no unequal one is NULL")]
    [DataRow("(1,NULL) = (2,2)", "integer:0", DisplayName = "Observed: one unequal item decides")]
    [DataRow("(1,NULL) < (1,2)", "null")]
    [DataRow("(1,NULL) < (2,0)", "integer:1")]
    [DataRow("(1,2) <> (1,NULL)", "null")]
    [DataRow("(1,2) <> (1,3)", "integer:1")]
    [DataRow("(1,2) IS (1,2)", "integer:1")]
    [DataRow("(1,NULL) IS (1,NULL)", "integer:1")]
    [DataRow("(1,NULL) IS (1,2)", "integer:0")]
    [DataRow("(1,2) IS NOT (1,3)", "integer:1")]
    [DataRow("(1, 'a') = (1, 'A' COLLATE NOCASE)", "integer:1", DisplayName = "Observed: each item pair has its own collation")]
    public void Apply_RowValues_CompareItemByItem(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("(1,2) = (1,2,3)")]
    [DataRow("(1,2) = 1")]
    [DataRow("1 + (1,2)")]
    [DataRow("(1,2)")]
    public void Apply_MisusedRowValue_IsRowValueMisused(string sql)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual("row value misused", message, "Observed, sqlite3 3.50.4.");
    }
}
