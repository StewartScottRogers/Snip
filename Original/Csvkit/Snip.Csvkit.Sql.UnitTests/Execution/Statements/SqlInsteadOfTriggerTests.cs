using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Writes to a view with INSTEAD OF triggers (sqlite.org <c>lang_createtrigger.html</c> section 3, SQLite 3.50.4). Every
/// transcript is observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlInsteadOfTriggerTests
{
    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a INT, b REAL, c); CREATE VIEW v AS SELECT a, b, c FROM t; CREATE TABLE log(x);
        CREATE TRIGGER i INSTEAD OF INSERT ON v BEGIN INSERT INTO t VALUES (new.a, new.b, new.c); INSERT INTO log VALUES (typeof(new.a) || typeof(new.b) || typeof(new.c)); END;
        INSERT INTO v VALUES ('1', 2, 3), (4, '5', NULL) RETURNING *; INSERT INTO v(c, a, c) SELECT 7, 8, 9; INSERT INTO v DEFAULT VALUES; INSERT INTO v(rowid, a) VALUES (99, 1);
        SELECT rowid, * FROM t; SELECT * FROM log;
        """,
        "'1',2.0,3\n4,'5',NULL\n1,1,2.0,3\n2,4,5.0,NULL\n3,8,NULL,7\n4,NULL,NULL,NULL\n5,1,NULL,NULL\n'textrealinteger'\n'integertextnull'\n'integernullinteger'\n'nullnullnull'\n'integernullnull'",
        DisplayName = "NEW has the values as given")]
    [DataRow(
        """
        CREATE TABLE t(a, b); CREATE VIEW v AS SELECT a, b FROM t; CREATE TRIGGER i INSTEAD OF INSERT ON v WHEN 0 BEGIN SELECT 1; END;
        INSERT INTO v VALUES (1);
        INSERT INTO v(zz) VALUES (1);
        INSERT INTO v VALUES (1, 2) ON CONFLICT DO NOTHING;
        UPDATE v SET a = 1;
        DELETE FROM v;
        INSERT INTO v VALUES (1, 2); SELECT * FROM t; DROP TRIGGER i; CREATE TRIGGER i INSTEAD OF INSERT ON v BEGIN SELECT new.rowid; END;
        INSERT INTO v VALUES (1, 2);
        CREATE VIEW c AS SELECT * FROM c; CREATE TRIGGER ci INSTEAD OF INSERT ON c BEGIN SELECT 1; END;
        INSERT INTO c VALUES (1);
        CREATE VIEW g AS SELECT * FROM gone; CREATE TRIGGER gi INSTEAD OF UPDATE ON g BEGIN SELECT 1; END;
        UPDATE g SET a = 1;
        """,
        "error: table v has 2 columns but 1 values were supplied\nerror: table v has no column named zz\nerror: cannot UPSERT a view\nerror: cannot modify v because it is a view\nerror: cannot modify v because it is a view\nerror: no such column: new.rowid\nerror: view c is circularly defined\nerror: no such table: main.gone",
        DisplayName = "Errors")]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE VIEW v AS SELECT a FROM t; CREATE VIEW w AS SELECT a FROM v;
        CREATE TRIGGER vi INSTEAD OF INSERT ON v BEGIN SELECT RAISE(IGNORE) WHERE new.a = 2; INSERT INTO t VALUES (new.a); END;
        CREATE TRIGGER wi INSTEAD OF INSERT ON w BEGIN INSERT INTO v VALUES (new.a + 1); INSERT INTO v SELECT a * 10 FROM w; END;
        INSERT INTO v VALUES (1), (2), (3) RETURNING a; INSERT INTO w VALUES (50); SELECT * FROM t;
        WITH v AS (SELECT 6 AS a) INSERT INTO v SELECT a FROM v; SELECT count(*) FROM t;
        """,
        "1\n3\n1\n3\n51\n10\n30\n510\n7",
        DisplayName = "A view on a view, IGNORE, and a WITH clause of the view's name")]
    public void Execute_InsertIntoAViewWithATrigger_RunsItsStatements(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a, b INT); INSERT INTO t VALUES (1, 1), (2, 2); CREATE VIEW v(x, y) AS SELECT a, b FROM t; CREATE TABLE log(x);
        CREATE TRIGGER u INSTEAD OF UPDATE OF y ON v BEGIN INSERT INTO log VALUES (old.x || old.y || '>' || new.x || new.y || typeof(new.y)); UPDATE t SET b = b + 100; END;
        UPDATE v SET y = '7' WHERE x > 1 RETURNING *; UPDATE v SET (x, y) = (7, x); UPDATE v SET y = (SELECT sum(b) FROM t WHERE a <= v.x); SELECT * FROM log; SELECT * FROM t;
        UPDATE v SET x = 1;
        UPDATE v SET y = 1 WHERE rowid = 1;
        UPDATE v SET y = 1 FROM v;
        UPDATE v SET zz = 1, y = 1;
        """,
        "2,7\n'22>27integer'\n'1101>71integer'\n'2102>72integer'\n'1301>1301integer'\n'2302>2803integer'\n1,501\n2,502\nerror: cannot modify v because it is a view\nerror: no such column: rowid\nerror: target object/alias may not appear in FROM clause: v\nerror: no such column: zz",
        DisplayName = "UPDATE, by the names set")]
    [DataRow(
        """
        CREATE TABLE t(a, b); INSERT INTO t VALUES (1, 1), (2, 2); CREATE TABLE f(x); INSERT INTO f VALUES (5), (6); CREATE VIEW v AS SELECT a, b FROM t; CREATE TABLE log(x);
        CREATE TRIGGER u INSTEAD OF UPDATE ON v BEGIN INSERT INTO log VALUES (old.a || '-' || new.b); END;
        UPDATE v SET b = x FROM f; SELECT * FROM log;
        """,
        "'1-5'\n'1-6'\n'2-5'\n'2-6'",
        DisplayName = "UPDATE FROM fires once for each joined row")]
    [DataRow(
        """
        CREATE TABLE t(a); INSERT INTO t VALUES (1), (2), (3); CREATE VIEW v AS SELECT a FROM t; CREATE TABLE log(x);
        CREATE TRIGGER d INSTEAD OF DELETE ON v BEGIN SELECT RAISE(IGNORE) WHERE old.a = 2; DELETE FROM t WHERE a = old.a; INSERT INTO log VALUES (old.a || (SELECT count(*) FROM v)); END;
        DELETE FROM v WHERE a > 0 RETURNING a; SELECT * FROM t; SELECT * FROM log;
        """,
        "1\n3\n2\n'12'\n'31'",
        DisplayName = "DELETE")]
    public void Execute_UpdateOrDeleteOfAViewWithATrigger_RunsItsStatements(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }
}
