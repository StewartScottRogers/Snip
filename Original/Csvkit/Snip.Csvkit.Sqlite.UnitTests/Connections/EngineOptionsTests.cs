using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sqlite.Connections;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary><c>--engine-option</c>: csvkit 2.2.0 <c>cli.py</c> lines 582-590 and SQLAlchemy 2.1.10 <c>engine/create.py</c>.</summary>
[TestClass]
public sealed class EngineOptionsTests
{
    [TestMethod]
    [DataRow("None", null)]
    [DataRow("True", true)]
    [DataRow("False", false)]
    [DataRow(" 1.5", 1.5)]
    [DataRow("'a b'", "a b")]
    [DataRow("\"a\"", "a")]
    [DataRow("SERIALIZABLE", "SERIALIZABLE")]
    [DataRow("a-b", "a-b")]
    [DataRow("a or b", "a or b")]
    public void Evaluate_Text_IsPythonsLiteralOrTheText(string text, object? expected)
    {
        Assert.AreEqual(expected, PythonLiteral.Evaluate(text));
    }

    [TestMethod]
    public void Evaluate_Integer_IsAnInteger()
    {
        Assert.AreEqual(new BigInteger(-12), PythonLiteral.Evaluate("-12"));
    }

    [TestMethod]
    [DataRow("None", false)]
    [DataRow("False", false)]
    [DataRow("0", false)]
    [DataRow("0.0", false)]
    [DataRow("''", false)]
    [DataRow("True", true)]
    [DataRow("2", true)]
    [DataRow("0.5", true)]
    [DataRow("no", true)]
    public void IsTrue_Value_IsPythonsTruth(string text, bool expected)
    {
        Assert.AreEqual(expected, PythonLiteral.IsTrue(PythonLiteral.Evaluate(text)));
    }

    /// <summary>parse_list catches ValueError only, so <c>ast.literal_eval</c>'s SyntaxError ends the run.</summary>
    [TestMethod]
    public void Parse_NamesSideBySide_IsPythonsSyntaxError()
    {
        AssertRefused(() => Parse("isolation_level", "READ UNCOMMITTED"), "SyntaxError", "invalid syntax (<unknown>, line 1)");
    }

    [TestMethod]
    public void RequireSupported_OptionsWithoutEffect_AreAccepted()
    {
        Parse("pool_size", "3", "future", "True", "echo", "False", "hide_parameters", "0", "isolation_level", "SERIALIZABLE").RequireSupported(false);
        Parse("max_overflow", "3", "echo_pool", "None").RequireSupported(true);
    }

    /// <summary>create.py lines 697-712: every option that is no parameter, in the order given.</summary>
    [TestMethod]
    public void RequireSupported_UnknownOptions_IsSqlalchemysTypeError()
    {
        const string Message = "Invalid argument(s) {0} sent to create_engine(), using configuration SQLiteDialect_pysqlite/{1}/Engine.  "
            + "Please check that the keyword arguments are appropriate for this combination of components.";

        AssertRefused(() => Parse("thick_mode", "True", "x", "1", "thick_mode", "1").RequireSupported(true), "TypeError", string.Format(null, Message, "'thick_mode','x'", "QueuePool"));
        AssertRefused(() => Parse("max_overflow", "3").RequireSupported(false), "TypeError", string.Format(null, Message, "'max_overflow'", "SingletonThreadPool"));
    }

    /// <summary>create.py lines 678-682.</summary>
    [TestMethod]
    public void RequireSupported_FutureOff_IsSqlalchemysError()
    {
        AssertRefused(() => Parse("future", "0").RequireSupported(true), "ArgumentError", "The 'future' parameter passed to create_engine() may only be set to True.");
    }

    [TestMethod]
    [DataRow("echo", "True")]
    [DataRow("connect_args", "{'timeout': 5}")]
    public void RequireSupported_WhatSnipLacks_IsRefused(string name, string value)
    {
        AssertRefused(() => Parse(name, value).RequireSupported(true), "NotImplementedError", $"Snip does not support the engine option '{name}'");
    }

    [TestMethod]
    [DataRow("None")]
    [DataRow("SERIALIZABLE")]
    [DataRow("read_uncommitted")]
    [DataRow("'READ UNCOMMITTED'")]
    public void RequireIsolationLevel_LevelOfSqlite_IsAccepted(string level)
    {
        Parse("isolation_level", level).RequireIsolationLevel();
        Parse().RequireIsolationLevel();
    }

    /// <summary>engine/default.py lines 1226-1240.</summary>
    [TestMethod]
    [DataRow("read_committed", "ArgumentError", "Invalid value 'READ COMMITTED' for isolation_level. Valid isolation levels for 'sqlite' are READ UNCOMMITTED, SERIALIZABLE, AUTOCOMMIT")]
    [DataRow("True", "AttributeError", "'bool' object has no attribute 'replace'")]
    [DataRow("1", "AttributeError", "'int' object has no attribute 'replace'")]
    [DataRow("1.0", "AttributeError", "'float' object has no attribute 'replace'")]
    [DataRow("AUTOCOMMIT", "NotImplementedError", "Snip does not support the isolation_level AUTOCOMMIT")]
    public void RequireIsolationLevel_AnyOther_IsRefused(string level, string type, string message)
    {
        AssertRefused(() => Parse("isolation_level", level).RequireIsolationLevel(), type, message);
    }

    private static EngineOptions Parse(params string[] namesAndValues) =>
        EngineOptions.Parse(namesAndValues.Chunk(2).Select(pair => KeyValuePair.Create(pair[0], pair[1])));

    private static void AssertRefused(Action action, string type, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(action);

        Assert.AreEqual(type, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }
}
