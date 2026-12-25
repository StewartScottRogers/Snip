using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// RAISE, and what an error or a conflict in a trigger does to the statement that fired it (sqlite.org
/// <c>lang_createtrigger.html</c> section 6, <c>lang_conflict.html</c>, SQLite 3.50.4). Every transcript is observed from the pinned
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlTriggerErrorTests
{
    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE log(x);
        CREATE TRIGGER last BEFORE INSERT ON t BEGIN INSERT INTO log VALUES ('last' || new.a); END;
        CREATE TRIGGER skip BEFORE INSERT ON t BEGIN INSERT INTO log VALUES ('skip' || new.a); SELECT RAISE(IGNORE) WHERE new.a = 2; INSERT INTO log VALUES ('end' || new.a); END;
        INSERT INTO t VALUES (1), (2), (3) RETURNING a; SELECT * FROM log;
        """,
        "1\n3\n'skip1'\n'end1'\n'last1'\n'skip2'\n'skip3'\n'end3'\n'last3'",
        DisplayName = "IGNORE in a BEFORE trigger skips the row and the triggers after it, and undoes nothing")]
    [DataRow(
        """
        CREATE TABLE t(a); INSERT INTO t VALUES (1), (2), (3); CREATE TABLE log(x);
        CREATE TRIGGER u BEFORE UPDATE ON t WHEN RAISE(IGNORE) BEGIN SELECT 1; END; CREATE TRIGGER d BEFORE DELETE ON t WHEN old.a = 2 BEGIN SELECT RAISE(IGNORE); END;
        CREATE TRIGGER l AFTER DELETE ON t BEGIN INSERT INTO log VALUES ('l'); END; CREATE TRIGGER i AFTER DELETE ON t BEGIN SELECT RAISE(IGNORE) WHERE old.a = 1; END;
        UPDATE t SET a = 9 RETURNING a; DELETE FROM t RETURNING a; SELECT * FROM t; SELECT * FROM log;
        """,
        "1\n3\n2\n'l'",
        DisplayName = "IGNORE for an UPDATE and a DELETE, and in an AFTER trigger")]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE s(id INTEGER PRIMARY KEY, b UNIQUE); INSERT INTO s VALUES (1,1),(2,2),(3,3);
        CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE s SET b = b + new.a WHERE id < 3; END;
        INSERT INTO t VALUES (1);
        INSERT OR IGNORE INTO t VALUES (1); SELECT * FROM s;
        INSERT OR REPLACE INTO t VALUES (1); SELECT * FROM s; SELECT count(*) FROM t;
        """,
        "error: UNIQUE constraint failed: s.b\n1,1\n2,2\n3,3\n1,2\n3,3\n2",
        DisplayName = "An UPDATE in a trigger does about a conflict what the INSERT says")]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE log(x);
        CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO log VALUES (new.a); SELECT RAISE(ABORT, 'no ' || new.a) FROM log WHERE new.a = 3; END;
        INSERT OR IGNORE INTO t VALUES (1), (2), (3);
        BEGIN; INSERT INTO t VALUES (7);
        INSERT OR FAIL INTO t VALUES (8), (3);
        COMMIT; SELECT * FROM t; SELECT * FROM log;
        """,
        "error: no 3\nerror: no 3\n7\n7",
        DisplayName = "ABORT undoes the statement and its triggers, even under OR IGNORE")]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE log(x);
        CREATE TRIGGER f AFTER INSERT ON t WHEN new.a = 3 BEGIN SELECT RAISE(FAIL, 1.5); END; CREATE TRIGGER b AFTER INSERT ON t WHEN new.a = 4 BEGIN SELECT RAISE(ROLLBACK, x'6162'); END;
        CREATE TRIGGER l BEFORE INSERT ON t BEGIN INSERT INTO log VALUES (new.a); END;
        INSERT INTO t VALUES (1), (3), (5);
        SELECT * FROM t; SELECT * FROM log;
        INSERT INTO t VALUES (4);
        BEGIN; INSERT INTO t VALUES (6);
        INSERT INTO t VALUES (4);
        COMMIT;
        SELECT * FROM t;
        """,
        "error: 1.5\n1\n3\n1\n3\nerror: ab\nerror: ab\nerror: cannot commit - no transaction is active\n1\n3",
        DisplayName = "FAIL keeps what was done before it, ROLLBACK undoes the transaction")]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE log(x); INSERT INTO log VALUES ('msg');
        CREATE TRIGGER o AFTER INSERT ON t WHEN new.a = 1 BEGIN SELECT RAISE(ABORT, 'x') FROM log LIMIT 1 OFFSET 1; SELECT RAISE(ABORT, 'y') FROM log LIMIT 0; END;
        CREATE TRIGGER s AFTER INSERT ON t WHEN new.a = 2 BEGIN SELECT RAISE(ABORT, (SELECT x FROM log)); END;
        INSERT INTO t VALUES (1);
        INSERT INTO t VALUES (2);
        SELECT * FROM t;
        """,
        "error: msg\n1",
        DisplayName = "The message is any value, and rows past LIMIT or OFFSET raise nothing")]
    public void Execute_Raise_EndsWhatSqliteEnds(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE a(id INTEGER PRIMARY KEY, v UNIQUE, n NOT NULL DEFAULT 1, CHECK (v <> 13)); CREATE TABLE b(x); INSERT INTO a VALUES (1, 1, 1), (2, 2, 2);
        CREATE TRIGGER r AFTER INSERT ON b BEGIN UPDATE a SET n = new.x WHERE id = 1; INSERT INTO a(v) VALUES (new.x); END;
        INSERT INTO b VALUES (10), (13);
        INSERT INTO b VALUES (10), (NULL);
        INSERT INTO b VALUES (10), (2);
        SELECT * FROM a; SELECT * FROM b; INSERT INTO b VALUES (3); SELECT * FROM a;
        """,
        "error: CHECK constraint failed: v <> 13\nerror: NOT NULL constraint failed: a.n\nerror: UNIQUE constraint failed: a.v\n1,1,1\n2,2,2\n1,1,3\n2,2,2\n3,3,1",
        DisplayName = "A constraint, held only to what the trigger's UPDATE sets")]
    [DataRow(
        """
        CREATE TABLE t(a); INSERT INTO t VALUES (1); CREATE TABLE ok(a); CREATE VIEW v AS SELECT a FROM t;
        CREATE TRIGGER i AFTER INSERT ON t BEGIN INSERT INTO ok VALUES (1); INSERT INTO nope VALUES (1); END; CREATE TRIGGER u AFTER UPDATE ON t BEGIN DELETE FROM ok WHERE zork(1); END; CREATE TRIGGER d BEFORE DELETE ON t BEGIN DELETE FROM v; END;
        INSERT INTO t VALUES (2);
        UPDATE t SET a = 5;
        DELETE FROM t;
        SELECT * FROM t; SELECT * FROM ok;
        """,
        "error: no such table: main.nope\nerror: no such function: zork\nerror: cannot modify v because it is a view\n1",
        DisplayName = "Names the trigger has wrong")]
    public void Execute_ErrorInATrigger_UndoesTheStatement(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a UNIQUE, b); CREATE TABLE u(a UNIQUE, n DEFAULT 7); INSERT INTO u VALUES (2, 0);
        CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO u(a) VALUES (new.a); END;
        INSERT INTO t VALUES (5, 5), (2, 2);
        INSERT OR FAIL INTO t VALUES (5, 5), (2, 2);
        SELECT * FROM t; SELECT * FROM u; INSERT OR IGNORE INTO t VALUES (2, 2), (6, 6), (2, 9); SELECT * FROM t; SELECT * FROM u;
        DELETE FROM t; INSERT OR REPLACE INTO t VALUES (2, 1); SELECT * FROM u; DROP TRIGGER r; DELETE FROM t;
        CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT OR IGNORE INTO u VALUES (new.a, 1); END;
        INSERT INTO t VALUES (2, 1), (8, 1); SELECT * FROM u; DELETE FROM t;
        INSERT OR ABORT INTO t VALUES (9, 1), (8, 1);
        SELECT * FROM t;
        """,
        "error: UNIQUE constraint failed: u.a\nerror: UNIQUE constraint failed: u.a\n5,5\n2,2\n2,0\n5,7\n5,5\n2,2\n6,6\n2,0\n5,7\n6,7\n5,7\n6,7\n2,7\n5,7\n6,7\n2,7\n8,1\nerror: UNIQUE constraint failed: u.a",
        DisplayName = "OR of the outer statement counts, else the trigger's own")]
    [DataRow(
        """
        CREATE TABLE t(a UNIQUE, b); CREATE TABLE u(a UNIQUE); INSERT INTO u VALUES (2); INSERT INTO t VALUES (1, 1);
        CREATE TRIGGER r AFTER UPDATE ON t BEGIN INSERT OR IGNORE INTO u VALUES (new.b); END; CREATE TRIGGER d AFTER DELETE ON t BEGIN INSERT OR IGNORE INTO u VALUES (2); END; CREATE TRIGGER i AFTER INSERT ON t BEGIN DELETE FROM t WHERE a = 1; INSERT INTO u VALUES (2) ON CONFLICT DO NOTHING; END;
        INSERT OR IGNORE INTO t VALUES (1, 2) ON CONFLICT (a) DO UPDATE SET b = 2;
        UPDATE t SET b = 2; INSERT OR FAIL INTO t VALUES (7, 7); SELECT * FROM t; SELECT * FROM u;
        """,
        "error: UNIQUE constraint failed: u.a\n7,7\n2",
        DisplayName = "DO UPDATE's triggers run under ABORT, a DELETE's under their own, and an ON CONFLICT clause stands")]
    public void Execute_ConflictInATrigger_TakesTheStatementsResolution(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }
}
