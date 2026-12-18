using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Functions.Registry;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// AND, OR, IS, <c>||</c> and the extract operators: sqlite.org <c>lang_expr.html</c> sections 2 and 14, SQLite 3.50.4
/// documentation. Rows marked observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlBinaryEvaluatorTests
{
    [TestMethod]
    [DataRow("1 AND 2.5", "integer:1")]
    [DataRow("1 AND 0", "integer:0")]
    [DataRow("0 AND NULL", "integer:0", DisplayName = "2: AND with NULL is 0 when the other operand is false")]
    [DataRow("NULL AND 0", "integer:0")]
    [DataRow("1 AND NULL", "null")]
    [DataRow("NULL AND NULL", "null")]
    [DataRow("NULL OR 1", "integer:1", DisplayName = "2: OR with NULL is 1 when the other operand is true")]
    [DataRow("1 OR NULL", "integer:1")]
    [DataRow("NULL OR 0", "null")]
    [DataRow("0 OR 0", "integer:0")]
    [DataRow("'english' OR '0'", "integer:0", DisplayName = "14: 'english' and '0' are false")]
    [DataRow("'1english' AND 0.1", "integer:1", DisplayName = "14: '1english' and 0.1 are true")]
    public void Evaluate_AndOr_IsThreeValued(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void Evaluate_AndWithFalseLeft_DoesNotEvaluateTheRight()
    {
        string value = Describe("0 AND nosuch");

        Assert.AreEqual("integer:0", value);
    }

    [TestMethod]
    [DataRow("NULL IS NULL", "integer:1", DisplayName = "2: IS is 1 when both operands are NULL")]
    [DataRow("1 IS NULL", "integer:0")]
    [DataRow("NULL IS NOT 1", "integer:1")]
    [DataRow("NULL IS NOT NULL", "integer:0")]
    [DataRow("1 IS 1.0", "integer:1")]
    [DataRow("'a' IS 'A'", "integer:0")]
    [DataRow("'a' IS NOT 'a'", "integer:0")]
    [DataRow("1 IS TRUE", "integer:1", DisplayName = "14: IS TRUE reads its left operand as a boolean")]
    [DataRow("2 IS TRUE", "integer:1")]
    [DataRow("0.5 IS TRUE", "integer:1")]
    [DataRow("0 IS FALSE", "integer:1")]
    [DataRow("'x' IS FALSE", "integer:1")]
    [DataRow("NULL IS TRUE", "integer:0")]
    [DataRow("NULL IS FALSE", "integer:0")]
    [DataRow("2 IS NOT TRUE", "integer:0")]
    [DataRow("NULL IS NOT FALSE", "integer:1")]
    [DataRow("1 IS \"true\"", "integer:0", DisplayName = "Observed: a double-quoted \"true\" is the string, not the boolean")]
    [DataRow("1 IS t.true", "integer:0", DisplayName = "A qualified name is a column, here 0")]
    [DataRow("1 IS yes", "integer:0", DisplayName = "Another bare name is a column, here 0")]
    public void Evaluate_Is_MatchesSqlite(string sql, string expected)
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithColumn("t.true", SqlValue.FromInteger(0), SqlAffinity.None)
            .WithColumn("yes", SqlValue.FromInteger(0), SqlAffinity.None);

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void Evaluate_IsTrueWhenAColumnIsNamedTrue_ComparesWithTheColumn()
    {
        FakeEvaluationScope scope = new FakeEvaluationScope().WithColumn("true", SqlValue.FromInteger(7), SqlAffinity.None);

        string value = Describe("7 IS true", scope);

        Assert.AreEqual("integer:1", value, "14: TRUE is the boolean only when no column has the name.");
    }

    [TestMethod]
    [DataRow("'a'||1", "text:a1", DisplayName = "2: || joins its operands as text")]
    [DataRow("1||2", "text:12")]
    [DataRow("1.5||''", "text:1.5")]
    [DataRow("1.0||''", "text:1.0", DisplayName = "Observed: a whole real keeps its .0")]
    [DataRow("(1e300*10)||''", "text:1.0e+301")]
    [DataRow("1e300*10||''", "real:1.0e+301", DisplayName = "2: || binds tighter than *, so this is 1e300*'10'")]
    [DataRow("x'41'||'b'", "text:Ab", DisplayName = "Observed: a BLOB joins as its text")]
    [DataRow("NULL||'a'", "null")]
    [DataRow("'a'||NULL", "null")]
    public void Evaluate_Concatenate_JoinsText(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("'j' -> 'p'", "->")]
    [DataRow("'j' ->> 'p'", "->>")]
    public void Evaluate_ExtractWithItsFunctionRegistered_CallsIt(string sql, string functionName)
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new FakeScalarFunction(functionName, 2));

        string value = Describe(sql, functions: functions);

        Assert.AreEqual("integer:2", value, "5: the extract operators call the functions \"->\" and \"->>\".");
    }

    [TestMethod]
    public void Evaluate_ExtractWithNoFunction_IsNoSuchFunction()
    {
        string message = ErrorOf("'j' -> 'p'");

        Assert.AreEqual("no such function: ->", message);
    }
}
