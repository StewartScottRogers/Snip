using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// What CREATE TRIGGER keeps and refuses (sqlite.org <c>lang_createtrigger.html</c>, SQLite 3.50.4). Every transcript is observed
/// from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateTriggerRunTests
{
    [TestMethod]
    [DataRow(
        """
        CREATE TABLE T(a); CREATE VIEW v AS SELECT a FROM t; CREATE TEMP TABLE o(a);
        CREATE   TRIGGER  /* x */ main . r /* y */ AFTER  INSERT ON "t" BEGIN select 1 ; END; CREATE TRIGGER IF NOT EXISTS v INSTEAD OF DELETE ON V FOR EACH ROW WHEN 1 BEGIN SELECT 1; END;
        CREATE TEMPORARY TRIGGER r AFTER INSERT ON t BEGIN SELECT * FROM main.t, temp.o; END; CREATE TRIGGER o1 AFTER INSERT ON o BEGIN SELECT 1; END; CREATE TRIGGER o2 AFTER INSERT ON temp.o BEGIN SELECT 1; END; CREATE TRIGGER temp.o3 AFTER INSERT ON main.T BEGIN SELECT 1; END;
        SELECT type, name, tbl_name, rootpage, sql FROM sqlite_schema WHERE type = 'trigger'; SELECT name, tbl_name, sql FROM sqlite_temp_schema WHERE type = 'trigger';
        """,
        "'trigger','r','t',0,'CREATE TRIGGER r /* y */ AFTER  INSERT ON \"t\" BEGIN select 1 ; END'\n'trigger','v','V',0,'CREATE TRIGGER v INSTEAD OF DELETE ON V FOR EACH ROW WHEN 1 BEGIN SELECT 1; END'\n'r','t','CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT * FROM main.t, temp.o; END'\n'o1','o','CREATE TRIGGER o1 AFTER INSERT ON o BEGIN SELECT 1; END'\n'o2','o','CREATE TRIGGER o2 AFTER INSERT ON temp.o BEGIN SELECT 1; END'\n'o3','T','CREATE TRIGGER o3 AFTER INSERT ON main.T BEGIN SELECT 1; END'",
        DisplayName = "Text, names and schemas")]
    public void Execute_CreateTrigger_KeepsSqlitesText(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE VIEW v AS SELECT a FROM t; CREATE TEMP TABLE o(a); CREATE TRIGGER ok AFTER INSERT ON t BEGIN SELECT 1; END;
        CREATE TRIGGER r AFTER INSERT ON nope BEGIN SELECT 1; END;
        CREATE TEMP TRIGGER r AFTER INSERT ON nope BEGIN SELECT 1; END;
        CREATE TRIGGER zz.r AFTER INSERT ON t BEGIN SELECT 1; END;
        CREATE TEMP TRIGGER temp.r AFTER INSERT ON t BEGIN SELECT 1; END;
        CREATE TRIGGER main.r AFTER INSERT ON temp.o BEGIN SELECT 1; END;
        CREATE TRIGGER main.r AFTER INSERT ON o BEGIN SELECT 1; END;
        CREATE TRIGGER r INSTEAD OF INSERT ON t BEGIN SELECT 1; END;
        CREATE TRIGGER r BEFORE INSERT ON V BEGIN SELECT 1; END;
        CREATE TRIGGER r AFTER INSERT ON v BEGIN SELECT 1; END;
        CREATE TRIGGER r AFTER INSERT ON sqlite_schema BEGIN SELECT 1; END;
        CREATE TRIGGER sqlite_r AFTER INSERT ON sqlite_schema BEGIN SELECT 1; END;
        CREATE TRIGGER OK INSTEAD OF INSERT ON t BEGIN SELECT 1; END;
        CREATE TRIGGER IF NOT EXISTS OK INSTEAD OF INSERT ON t BEGIN SELECT 1; END;
        CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT * FROM temp.o; END;
        CREATE TRIGGER r AFTER INSERT ON t WHEN 1 IN temp.o BEGIN SELECT 1; END;
        CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO t SELECT a FROM temp.o; END;
        CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO t VALUES (1) ON CONFLICT (a) DO UPDATE SET a = (SELECT a FROM temp.o); END;
        CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE t SET a = 1 FROM temp.o; END;
        CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE t SET a = (SELECT a FROM temp.o); END;
        CREATE TRIGGER r AFTER INSERT ON t BEGIN DELETE FROM t WHERE EXISTS (SELECT 1 FROM temp.o); END;
        SELECT name FROM sqlite_schema WHERE type = 'trigger';
        """,
        "error: no such table: main.nope\nerror: no such table: nope\nerror: unknown database zz\nerror: temporary trigger may not have qualified name\nerror: trigger r cannot reference objects in database temp\nerror: no such table: main.o\nerror: cannot create INSTEAD OF trigger on table: t\nerror: cannot create BEFORE trigger on view: V\nerror: cannot create AFTER trigger on view: v\nerror: cannot create trigger on system table\nerror: object name reserved for internal use: sqlite_r\nerror: trigger OK already exists\nerror: trigger r cannot reference objects in database temp\nerror: trigger r cannot reference objects in database temp\nerror: trigger r cannot reference objects in database temp\nerror: trigger r cannot reference objects in database temp\nerror: trigger r cannot reference objects in database temp\nerror: trigger r cannot reference objects in database temp\nerror: trigger r cannot reference objects in database temp\n'ok'",
        DisplayName = "Each check, in turn")]
    [DataRow(
        """
        CREATE TABLE t(a); BEGIN; CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT RAISE(ABORT, 'r'); END;
        INSERT INTO t VALUES (1);
        ROLLBACK; INSERT INTO t VALUES (2); CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT RAISE(ABORT, 'r'); END;
        INSERT INTO t VALUES (3);
        DROP TRIGGER r; INSERT INTO t VALUES (4); SELECT * FROM t;
        """,
        "error: r\nerror: r\n2\n4",
        DisplayName = "Undone and dropped")]
    public void Execute_CreateTriggerSqliteRefuses_IsSqlitesError(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow("sqlite_sequence")]
    [DataRow("sqlite_schema")]
    public void Execute_CreateTriggerOnASystemTable_IsSqlitesError(string table) => Assert.AreEqual(
        "cannot create trigger on system table",
        ErrorOf($"CREATE TABLE t(a INTEGER PRIMARY KEY AUTOINCREMENT); CREATE TRIGGER r AFTER INSERT ON {table} BEGIN SELECT 1; END"));
}
