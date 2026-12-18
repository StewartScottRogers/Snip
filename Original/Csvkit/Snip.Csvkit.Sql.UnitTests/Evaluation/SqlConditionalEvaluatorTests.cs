using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// BETWEEN and CASE: sqlite.org <c>lang_expr.html</c> sections 6 and 7, SQLite 3.50.4 documentation. Rows marked
/// observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlConditionalEvaluatorTests
{
    [TestMethod]
    [DataRow("2 BETWEEN 1 AND 3", "integer:1")]
    [DataRow("2 BETWEEN 3 AND 1", "integer:0")]
    [DataRow("2 NOT BETWEEN 1 AND 3", "integer:0")]
    [DataRow("4 NOT BETWEEN 1 AND 3", "integer:1")]
    [DataRow("NULL BETWEEN 1 AND 3", "null", DisplayName = "6: x >= y AND x <= z, NULL when x is")]
    [DataRow("2 BETWEEN NULL AND 3", "null", DisplayName = "6: NULL AND true is NULL")]
    [DataRow("5 BETWEEN NULL AND 3", "integer:0", DisplayName = "6: NULL AND false is false")]
    [DataRow("0 BETWEEN 1 AND NULL", "integer:0")]
    [DataRow("2 NOT BETWEEN NULL AND 3", "null")]
    [DataRow("'b' BETWEEN 'A' AND 'C'", "integer:0", DisplayName = "Observed: BINARY, so 'b' > 'C'")]
    [DataRow("'b' COLLATE NOCASE BETWEEN 'A' AND 'C'", "integer:1", DisplayName = "datatype3 7.1: x's collation in both comparisons")]
    [DataRow("(1,2) BETWEEN (0,0) AND (2,2)", "integer:1", DisplayName = "Observed: row values compare item by item")]
    public void EvaluateBetween_Bounds_IsTwoComparisons(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void EvaluateBetween_ColumnOperand_AppliesItsAffinityToEachBound()
    {
        FakeEvaluationScope scope = new FakeEvaluationScope().WithColumn("b", SqlValue.FromInteger(5), SqlAffinity.Integer);

        string value = Describe("b BETWEEN '4' AND '6'", scope);

        Assert.AreEqual("integer:1", value, "datatype3 4.2: treated as two comparisons, each converting its bound.");
    }

    [TestMethod]
    [DataRow("CASE WHEN 0 THEN 'a' WHEN 1 THEN 'b' ELSE 'c' END", "text:b", DisplayName = "7: the first true WHEN")]
    [DataRow("CASE WHEN 0 THEN 'a' ELSE 'c' END", "text:c", DisplayName = "7: no WHEN true gives the ELSE")]
    [DataRow("CASE WHEN 0 THEN 'a' END", "null", DisplayName = "7: no WHEN true and no ELSE gives NULL")]
    [DataRow("CASE WHEN NULL THEN 'a' ELSE 'c' END", "text:c", DisplayName = "7: a NULL WHEN is untrue")]
    [DataRow("CASE WHEN 'english' THEN 1 WHEN '1x' THEN 2 END", "integer:2", DisplayName = "Observed: WHENs read as booleans")]
    [DataRow("CASE 2 WHEN 1 THEN 'a' WHEN 2 THEN 'b' END", "text:b", DisplayName = "7: the first WHEN equal to the base")]
    [DataRow("CASE 3 WHEN 1 THEN 'a' ELSE 'c' END", "text:c")]
    [DataRow("CASE 3 WHEN 1 THEN 'a' END", "null")]
    [DataRow("CASE NULL WHEN NULL THEN 'y' ELSE 'n' END", "text:n", DisplayName = "7: a NULL base gives the ELSE")]
    [DataRow("CASE NULL WHEN 1 THEN 'y' END", "null")]
    [DataRow("CASE 1 WHEN '1' THEN 'y' ELSE 'n' END", "text:n", DisplayName = "Observed: compared as =, no affinity on either side")]
    [DataRow("CASE 0 WHEN 0.0 THEN 'eq' END", "text:eq")]
    [DataRow("CASE 'a' WHEN 'A' COLLATE NOCASE THEN 'y' ELSE 'n' END", "text:y", DisplayName = "7: the = operator's collation rules")]
    [DataRow("CASE WHEN 1 THEN 'a' ELSE nosuch END", "text:a", DisplayName = "7: lazy; the ELSE is never evaluated")]
    public void EvaluateCase_Branches_ChoosesTheFirstMatch(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void EvaluateCase_ColumnBase_ComparesWithItsAffinityAndCollation()
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithColumn("a", SqlValue.FromText("x"), SqlAffinity.Text, SqlCollations.NoCase)
            .WithColumn("b", SqlValue.FromInteger(5), SqlAffinity.Integer);

        string text = Describe("CASE a WHEN 'X' THEN 1 ELSE 0 END", scope);
        string number = Describe("CASE b WHEN '5' THEN 1 ELSE 0 END", scope);

        Assert.AreEqual("integer:1", text, "Observed: a NOCASE column base matches 'X'.");
        Assert.AreEqual("integer:1", number, "7: as the left of =, the INTEGER column converts '5'.");
    }
}
