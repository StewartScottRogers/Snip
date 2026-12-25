using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// CREATE TRIGGER (sqlite.org <c>lang_createtrigger.html</c>, SQLite 3.50.4). The errors are observed from the pinned sqlite3
/// 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateTriggerParserTests
{
    [TestMethod]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN END;", "near \"END\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1;; END;", "near \";\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN; SELECT 1; END;", "near \";\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t FOR EACH STATEMENT BEGIN SELECT 1; END;", "near \"STATEMENT\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t FOR ROW BEGIN SELECT 1; END;", "near \"ROW\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t WHEN BEGIN SELECT 1; END;", "near \"SELECT\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t WHEN 1 FOR EACH ROW BEGIN SELECT 1; END;", "near \"FOR\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT OF a ON t BEGIN SELECT 1; END;", "near \"OF\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER UPDATE OF (a) ON t BEGIN SELECT 1; END;", "near \"(\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER ON t BEGIN SELECT 1; END;", "near \"ON\": syntax error")]
    [DataRow("CREATE TRIGGER r INSTEAD INSERT ON t BEGIN SELECT 1; END;", "near \"INSERT\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON a.b.c BEGIN SELECT 1; END;", "near \".\": syntax error")]
    [DataRow("CREATE UNIQUE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END;", "near \"TRIGGER\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN CREATE TABLE x(a); END;", "near \"CREATE\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN \"SELECT\" 1; END;", "near \"\"SELECT\"\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO main.t VALUES (1, 2); END;", "qualified table names are not allowed on INSERT, UPDATE, and DELETE statements within triggers")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE main.t SET a = 1; END;", "qualified table names are not allowed on INSERT, UPDATE, and DELETE statements within triggers")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN DELETE FROM main.t; END;", "qualified table names are not allowed on INSERT, UPDATE, and DELETE statements within triggers")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO t DEFAULT VALUES; END;", "near \"DEFAULT\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO t AS q VALUES (1, 2); END;", "near \"AS\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE t AS q SET a = 1; END;", "near \"AS\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN DELETE FROM t AS q; END;", "near \"AS\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN DELETE FROM t NOT INDEXED; END;", "the NOT INDEXED clause is not allowed on UPDATE or DELETE statements within triggers")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE t INDEXED BY i SET a = 1; END;", "the INDEXED BY clause is not allowed on UPDATE or DELETE statements within triggers")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO t VALUES (1, 2) RETURNING a; END;", "cannot use RETURNING in a trigger")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE t SET a = 1 RETURNING a; END;", "near \"RETURNING\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN DELETE FROM t RETURNING a; END;", "near \"RETURNING\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN WITH x AS (SELECT 1) INSERT INTO t SELECT 1, 2; END;", "near \"INSERT\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO t VALUES (?, 1); END;", "trigger cannot use variables")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t WHEN :x BEGIN SELECT 1; END;", "trigger cannot use variables")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT RAISE(ABORT); END;", "near \")\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT RAISE(REPLACE, 'x'); END;", "near \"REPLACE\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END foo;", "near \"foo\": syntax error")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END; SELECT RAISE(IGNORE);", "RAISE() may only be used within a trigger-program")]
    [DataRow("CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1;", "incomplete input")]
    public void Parse_WhatATriggerMayNotHold_IsSqlitesError(string sql, string message)
    {
        string error = Assert.ThrowsExactly<SqlException>(() => SqlStatementParser.Parse(sql, new SqlSelectParser())).Message;

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("INSERT", SqlTriggerTime.Before, SqlTriggerEvent.Insert, "")]
    [DataRow("BEFORE DELETE", SqlTriggerTime.Before, SqlTriggerEvent.Delete, "")]
    [DataRow("AFTER UPDATE", SqlTriggerTime.After, SqlTriggerEvent.Update, "")]
    [DataRow("INSTEAD OF UPDATE OF a, 'b'", SqlTriggerTime.InsteadOf, SqlTriggerEvent.Update, "a b")]
    public void Parse_TimeAndEvent_AreKept(string written, SqlTriggerTime time, SqlTriggerEvent triggerEvent, string columns)
    {
        SqlCreateTriggerStatement trigger = Parse($"CREATE TRIGGER r {written} ON t BEGIN SELECT 1; END");

        Assert.AreEqual(time, trigger.Time);
        Assert.AreEqual(triggerEvent, trigger.Event);
        Assert.AreEqual(columns, string.Join(' ', trigger.UpdateOf));
    }

    [TestMethod]
    public void Parse_EveryPart_IsKept()
    {
        SqlCreateTriggerStatement trigger = Parse(
            """
            CREATE TEMP TRIGGER IF NOT EXISTS temp.r AFTER INSERT ON main.t FOR EACH ROW WHEN new.a IN w BEGIN VALUES (1); WITH x AS (SELECT 1) SELECT * FROM x;
            REPLACE INTO t SELECT a FROM m.n; INSERT INTO t VALUES (1) ON CONFLICT DO NOTHING; UPDATE t SET a = (SELECT 1 FROM p) FROM q; DELETE FROM t WHERE EXISTS (SELECT 1 FROM s); END ;
            """);

        Assert.IsTrue(trigger.IsTemporary);
        Assert.IsTrue(trigger.IfNotExists);
        Assert.AreEqual(new SqlQualifiedName("temp", "r"), trigger.Trigger);
        Assert.AreEqual(new SqlQualifiedName("main", "t"), trigger.On);
        Assert.IsNotNull(trigger.When);
        Assert.HasCount(6, trigger.Body);
        Assert.StartsWith("r AFTER INSERT ON main.t FOR", trigger.Definition);
        Assert.EndsWith("END", trigger.Definition);
        Assert.AreEqual("w m.n q p s", string.Join(' ', trigger.Named.Select(SqlCatalogue.Qualified)));
    }

    /// <summary>What only a trigger allows or forbids is as before after it.</summary>
    [TestMethod]
    public void Parse_StatementAfterATrigger_IsNoTriggersAnyMore()
    {
        SqlList<SqlStatement> statements = SqlStatementParser.Parse(
            "CREATE TRIGGER r INSERT ON t BEGIN SELECT RAISE(IGNORE); END; INSERT INTO main.t AS q VALUES (?) RETURNING a; DELETE FROM main.t AS q NOT INDEXED",
            new SqlSelectParser());

        Assert.HasCount(3, statements);
    }

    private static SqlCreateTriggerStatement Parse(string sql) =>
        (SqlCreateTriggerStatement)SqlStatementParser.Parse(sql, new SqlSelectParser()).Single();
}
