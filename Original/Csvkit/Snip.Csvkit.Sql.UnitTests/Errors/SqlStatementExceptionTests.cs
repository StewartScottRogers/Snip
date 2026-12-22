namespace Snip.Csvkit.Sql.Errors;

/// <summary>
/// Pins the text of SQLAlchemy 2.1.10's errors (tag <c>rel_2_1_10</c>, <c>lib/sqlalchemy/exc.py</c> and
/// <c>lib/sqlalchemy/sql/util.py</c>), read from its source.
/// </summary>
[TestClass]
public sealed class SqlStatementExceptionTests
{
    private const string Link = "(Background on this error at: https://sqlalche.me/e/21/gkpj)";

    private static readonly SqlException Unique = new("UNIQUE constraint failed: t.a", PythonSqliteErrorClass.IntegrityError);

    [TestMethod]
    public void FromDriver_NoParameters_HasTheStatementAndTheLink()
    {
        SqlException exists = new("table t already exists");

        SqlStatementException error = SqlStatementException.FromDriver(exists, "\nCREATE TABLE t (a)\n\n", SqlStatementParameters.None);

        Assert.AreEqual(
            "(sqlite3.OperationalError) table t already exists\n[SQL: \nCREATE TABLE t (a)\n\n]\n(Background on this error at: https://sqlalche.me/e/21/e3q8)",
            error.Message,
            "exc.py line 581, StatementError._sql_message: no parameters line when params is empty.");
        Assert.AreEqual("OperationalError", error.TypeName);
        Assert.AreSame(exists, error.InnerException);
    }

    [TestMethod]
    [DataRow(PythonSqliteErrorClass.OperationalError, "OperationalError", "e3q8")]
    [DataRow(PythonSqliteErrorClass.IntegrityError, "IntegrityError", "gkpj")]
    [DataRow(PythonSqliteErrorClass.ProgrammingError, "ProgrammingError", "f405")]
    [DataRow(PythonSqliteErrorClass.DataError, "DataError", "9h9h")]
    [DataRow(PythonSqliteErrorClass.DatabaseError, "DatabaseError", "4xp6")]
    public void FromDriver_EachClass_HasSqlAlchemysNameAndCode(PythonSqliteErrorClass pythonClass, string typeName, string code)
    {
        SqlStatementException error = SqlStatementException.FromDriver(new SqlException("m", pythonClass), "s", SqlStatementParameters.None);

        Assert.AreEqual(typeName, error.TypeName, "exc.py line 674, DBAPIError.instance.");
        Assert.AreEqual($"(sqlite3.{typeName}) m\n[SQL: s]\n(Background on this error at: https://sqlalche.me/e/21/{code})", error.Message, "exc.py lines 834, 840, 846, 852 and 864, each class's code.");
    }

    [TestMethod]
    public void FromDriver_NoStatement_HasNoStatementOrParametersLine()
    {
        SqlStatementException error = SqlStatementException.FromDriver(Unique, string.Empty, SqlStatementParameters.OfRows([["1"]]));

        Assert.AreEqual("(sqlite3.IntegrityError) UNIQUE constraint failed: t.a\n" + Link, error.Message, "exc.py line 581, StatementError._sql_message: `if self.statement`.");
    }

    [TestMethod]
    public void FromDriver_OneRow_ShowsATuple()
    {
        string two = ParametersLineOf(SqlStatementParameters.OfRows([["1", "'x'"]]));
        string one = ParametersLineOf(SqlStatementParameters.OfRows([["None"]]));

        Assert.AreEqual("[parameters: (1, 'x')]", two, "util.py line 785, _repr_param_tuple.");
        Assert.AreEqual("[parameters: (None,)]", one, "util.py line 785, _repr_param_tuple: a comma after a lone value.");
    }

    [TestMethod]
    public void FromDriver_SeveralRows_ShowsAListOfTuples()
    {
        string line = ParametersLineOf(SqlStatementParameters.OfRows([["1", "2"], ["3", "4"]]));
        string ten = ParametersLineOf(SqlStatementParameters.OfRows(Rows(10)));

        Assert.AreEqual("[parameters: [(1, 2), (3, 4)]]", line, "util.py line 699, _repr_multi.");
        Assert.AreEqual("[parameters: [(1,), (2,), (3,), (4,), (5,), (6,), (7,), (8,), (9,), (10,)]]", ten, "util.py line 654, _repr_params.__repr__: only more than 10 are cut.");
    }

    [TestMethod]
    public void FromDriver_MoreThanTenRows_ShowsTheFirstEightAndTheLastTwo()
    {
        string line = ParametersLineOf(SqlStatementParameters.OfRows(Rows(12)));

        Assert.AreEqual(
            "[parameters: [(1,), (2,), (3,), (4,), (5,), (6,), (7,), (8,)  ... displaying 10 of 12 total bound parameter sets ...  (11,), (12,)]]",
            line,
            "util.py line 654, _repr_params.__repr__.");
    }

    [TestMethod]
    public void FromDriver_LongValue_IsCutInTheMiddle()
    {
        string kept = ParametersLineOf(SqlStatementParameters.OfRows([[new string('a', 300)]]));
        string cut = ParametersLineOf(SqlStatementParameters.OfRows([[new string('a', 150) + "xyz" + new string('b', 150)]]));

        Assert.AreEqual($"[parameters: ({new string('a', 300)},)]", kept, "util.py line 574, _repr_base.trunc: 300 characters are kept.");
        Assert.AreEqual($"[parameters: ({new string('a', 150)} ... (3 characters truncated) ... {new string('b', 150)},)]", cut, "util.py line 574, _repr_base.trunc.");
    }

    /// <summary>Python counts code points, so a character outside the BMP is one, and is never cut in half.</summary>
    [TestMethod]
    public void FromDriver_LongValueOutsideTheBmp_IsCutByCodePoint()
    {
        static string Emoji(int count) => string.Concat(Enumerable.Repeat("\U0001F600", count));

        string kept = ParametersLineOf(SqlStatementParameters.OfRows([[Emoji(300)]]));
        string cut = ParametersLineOf(SqlStatementParameters.OfRows([[Emoji(301)]]));

        Assert.AreEqual($"[parameters: ({Emoji(300)},)]", kept);
        Assert.AreEqual($"[parameters: ({Emoji(150)} ... (1 characters truncated) ... {Emoji(150)},)]", cut, "util.py line 574, _repr_base.trunc.");
    }

    [TestMethod]
    public void FromDriver_MoreThanAHundredValues_ShowsTheFirstAndLastFifty()
    {
        string[] values = [.. Enumerable.Range(1, 103).Select(number => $"{number}")];

        string kept = ParametersLineOf(SqlStatementParameters.OfRows([values[..100]]));
        string cut = ParametersLineOf(SqlStatementParameters.OfRows([values]));

        Assert.AreEqual($"[parameters: ({string.Join(", ", values[..100])})]", kept, "util.py line 727, _get_batches: max_params is 100.");
        Assert.AreEqual($"[parameters: ({string.Join(", ", values[..50])} ... 3 parameters truncated ... {string.Join(", ", values[^50..])})]", cut, "util.py line 785, _repr_param_tuple.");
    }

    [TestMethod]
    public void FromConversion_UnconvertedRows_IsAStatementErrorWithNoLink()
    {
        OverflowException cause = new("date value out of range");
        SqlStatementParameters parameters = SqlStatementParameters.OfUnconvertedRows(["{'d': 1}", "{'d': 2}"]);

        SqlStatementException error = SqlStatementException.FromConversion(cause, "OverflowError", "INSERT INTO t (d) VALUES (?)", parameters);

        Assert.AreEqual("StatementError", error.TypeName);
        Assert.AreEqual(
            "(builtins.OverflowError) date value out of range\n[SQL: INSERT INTO t (d) VALUES (?)]\n[parameters: [{'d': 1}, {'d': 2}]]",
            error.Message,
            "exc.py line 674, DBAPIError.instance: StatementError has no code; util.py line 809, _repr_param_list.");
        Assert.AreSame(cause, error.InnerException);
    }

    private static string[][] Rows(int count) => [.. Enumerable.Range(1, count).Select(number => new[] { $"{number}" })];

    private static string ParametersLineOf(SqlStatementParameters parameters)
    {
        string message = SqlStatementException.FromDriver(Unique, "INSERT", parameters).Message;
        const string Start = "(sqlite3.IntegrityError) UNIQUE constraint failed: t.a\n[SQL: INSERT]\n";
        Assert.StartsWith(Start, message);
        Assert.EndsWith("\n" + Link, message);
        return message[Start.Length..^(Link.Length + 1)];
    }
}
