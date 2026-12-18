using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// The LIKE, GLOB, REGEXP and MATCH operators: sqlite.org <c>lang_expr.html</c> section 5, SQLite 3.50.4 documentation.
/// Messages are observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlPatternEvaluatorTests
{
    [TestMethod]
    [DataRow("'aBc' LIKE 'abc'", "integer:1")]
    [DataRow("'abc' NOT LIKE 'a%'", "integer:0")]
    [DataRow("12 LIKE '1%'", "integer:1", DisplayName = "Observed: operands match as text")]
    [DataRow("x'41' LIKE 'a'", "integer:1")]
    [DataRow("'a%c' LIKE 'a\\%c' ESCAPE '\\'", "integer:1", DisplayName = "5: ESCAPE")]
    [DataRow("'a_c' NOT LIKE 'a\\_c' ESCAPE '\\'", "integer:0")]
    [DataRow("'a' LIKE 'A%' ESCAPE 'A'", "integer:0", DisplayName = "Observed: the escape character escapes even a letter")]
    [DataRow("'a1' LIKE 'a%' ESCAPE 1", "integer:1", DisplayName = "Observed: an escape of 1 is the text '1'")]
    [DataRow("NULL LIKE 'a'", "null")]
    [DataRow("'a' LIKE NULL", "null")]
    [DataRow("'a' LIKE 'a' ESCAPE NULL", "null", DisplayName = "Observed: a NULL escape gives NULL")]
    [DataRow("'a' NOT LIKE 'a' ESCAPE NULL", "null")]
    [DataRow("'ab' LIKE 'a' || '%'", "integer:1")]
    public void Evaluate_Like_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("'a' LIKE 'a' ESCAPE 'xy'")]
    [DataRow("'a' LIKE 'a' ESCAPE ''")]
    [DataRow("NULL LIKE 'a' ESCAPE 'xy'")]
    [DataRow("'a' LIKE NULL ESCAPE 'xy'")]
    public void Evaluate_LikeEscapeNotOneCharacter_IsAnError(string sql)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual("ESCAPE expression must be a single character", message);
    }

    [TestMethod]
    [DataRow("'abc' GLOB 'a*'", "integer:1")]
    [DataRow("'abc' GLOB 'A*'", "integer:0")]
    [DataRow("'abc' NOT GLOB 'A*'", "integer:1")]
    [DataRow("12 GLOB '1*'", "integer:1")]
    [DataRow("NULL GLOB 'a'", "null")]
    [DataRow("'a' NOT GLOB NULL", "null")]
    public void Evaluate_Glob_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void Evaluate_GlobWithEscape_IsWrongNumberOfArguments()
    {
        string message = ErrorOf("'a' GLOB 'a' ESCAPE 'x'");

        Assert.AreEqual("wrong number of arguments to function GLOB()", message, "Observed: the operator named as written, GLOB here.");
    }

    [TestMethod]
    public void Evaluate_RegexpWithNoFunction_IsNoSuchFunction()
    {
        string message = ErrorOf("'a' REGEXP 'a'");

        Assert.AreEqual(
            "no such function: REGEXP",
            message,
            "5: no regexp() is defined by default and CPython's sqlite3 registers none; the shell names the operator as written (inferred: the shell defines regexp()).");
    }

    [TestMethod]
    public void Evaluate_RegexpRegisteredWithoutEscapeArgument_IsWrongNumberOfArguments()
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new ContainsFunction("regexp", 2));

        string message = ErrorOf("'a' REGEXP 'b' ESCAPE 'c'", functions: functions);

        Assert.AreEqual("wrong number of arguments to function REGEXP()", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("'abc' REGEXP 'b'", "integer:1")]
    [DataRow("'abc' NOT REGEXP 'b'", "integer:0")]
    [DataRow("'abc' REGEXP 'z'", "integer:0")]
    public void Evaluate_RegexpRegistered_CallsRegexpWithPatternFirst(string sql, string expected)
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new ContainsFunction("regexp", 2));

        string value = Describe(sql, functions: functions);

        Assert.AreEqual(expected, value, "5: X REGEXP Y calls regexp(Y, X).");
    }

    [TestMethod]
    public void Evaluate_RegexpWithEscape_PassesItAsAThirdArgument()
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new ContainsFunction("regexp", 3));

        string value = Describe("'abc' REGEXP 'b' ESCAPE 'x'", functions: functions);

        Assert.AreEqual("integer:1", value);
    }

    [TestMethod]
    public void Evaluate_MatchWithNoFunction_IsUnableToUseMatch()
    {
        string message = ErrorOf("'a' MATCH 'a'");

        Assert.AreEqual("unable to use function MATCH in the requested context", message);
    }

    [TestMethod]
    public void Evaluate_MatchRegistered_CallsMatchWithPatternFirst()
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new ContainsFunction("match", 2));

        string value = Describe("'abc' MATCH 'c'", functions: functions);

        Assert.AreEqual("integer:1", value, "5: X MATCH Y calls match(Y, X).");
    }

    /// <summary>A function that is 1 when its second argument's text contains its first's.</summary>
    private sealed class ContainsFunction(string name, int argumentCount) : IScalarFunction
    {
        public string Name => name;

        public int ArgumentCount => argumentCount;

        public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
            SqlValue.FromInteger(arguments[1].Text.Contains(arguments[0].Text, StringComparison.Ordinal) ? 1 : 0);
    }
}
