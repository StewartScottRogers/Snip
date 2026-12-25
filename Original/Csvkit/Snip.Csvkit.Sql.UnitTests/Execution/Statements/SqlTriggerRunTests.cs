using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// The order and the rows BEFORE and AFTER triggers run for (sqlite.org <c>lang_createtrigger.html</c>, SQLite 3.50.4). Every
/// transcript is observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlTriggerRunTests
{
    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(id INTEGER PRIMARY KEY, a INT, b DEFAULT 'd'); CREATE TABLE log(x);
        CREATE TRIGGER b BEFORE INSERT ON t BEGIN INSERT INTO log VALUES('before ' || new.id || typeof(new.a) || new.b || (SELECT count(*) FROM t)); END;
        CREATE TRIGGER a AFTER INSERT ON t BEGIN INSERT INTO log VALUES('after ' || new.rowid || typeof(new.a) || new.b || (SELECT count(*) FROM t)); END;
        INSERT INTO t(a) VALUES ('5'); INSERT INTO t VALUES ('7', 'x', NULL), ('8', 'x', 'y');
        SELECT * FROM log; SELECT * FROM t;
        """,
        "'before -1integerd0'\n'after 1integerd1'\nNULL\nNULL\n'before 8texty2'\n'after 8texty3'\n1,5,'d'\n7,'x',NULL\n8,'x','y'",
        DisplayName = "NEW is converted; its rowid is -1 until one is chosen")]
    [DataRow(
        """
        CREATE TABLE t(a);
        CREATE TRIGGER b BEFORE INSERT ON t BEGIN INSERT INTO t VALUES ('from b'); END;
        INSERT INTO t VALUES (1), (2);
        SELECT rowid, a FROM t;
        """,
        "1,'from b'\n2,1\n3,'from b'\n4,2",
        DisplayName = "The rowid is chosen after the BEFORE trigger")]
    [DataRow(
        """
        CREATE TABLE t(id INTEGER PRIMARY KEY, a INT NOT NULL CHECK (a > 0)) STRICT;
        CREATE TRIGGER b BEFORE INSERT ON t BEGIN SELECT RAISE(IGNORE); END;
        INSERT INTO t VALUES ('x', 1);
        INSERT INTO t VALUES (1, 'x');
        INSERT INTO t VALUES (1, NULL), (2, -1), (3, 1);
        SELECT count(*) FROM t;
        """,
        "error: datatype mismatch\nerror: cannot store TEXT value in INT column t.a\n0",
        DisplayName = "A wrong rowid or STRICT type is found before the BEFORE trigger, NOT NULL and CHECK after it")]
    [DataRow(
        """
        CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES (1, 1); CREATE TABLE log(x);
        CREATE TRIGGER bi BEFORE INSERT ON t BEGIN INSERT INTO log VALUES ('bi'); END; CREATE TRIGGER ai AFTER INSERT ON t BEGIN INSERT INTO log VALUES ('ai'); END;
        CREATE TRIGGER bu BEFORE UPDATE OF B ON t BEGIN INSERT INTO log VALUES ('bu' || old.b || new.b); END; CREATE TRIGGER au AFTER UPDATE ON t BEGIN INSERT INTO log VALUES ('au' || old.b || new.b); END;
        CREATE TRIGGER bd BEFORE DELETE ON t BEGIN INSERT INTO log VALUES ('bd'); END; CREATE TRIGGER no AFTER UPDATE OF a ON t BEGIN INSERT INTO log VALUES ('no'); END;
        INSERT OR IGNORE INTO t VALUES (1, 2); INSERT INTO log VALUES ('--');
        INSERT INTO t VALUES (1, 3) ON CONFLICT (a) DO UPDATE SET b = excluded.b RETURNING *; INSERT INTO log VALUES ('--');
        INSERT INTO t VALUES (1, 4) ON CONFLICT (a) DO UPDATE SET b = 4 WHERE 0; INSERT INTO log VALUES ('--');
        REPLACE INTO t VALUES (1, 5); SELECT * FROM log; SELECT * FROM t;
        """,
        "1,3\n'bi'\n'--'\n'bi'\n'bu13'\n'au13'\n'--'\n'bi'\n'--'\n'bi'\n'ai'\n1,5",
        DisplayName = "A row then ignored has run the BEFORE trigger, an upsert the UPDATE triggers")]
    [DataRow(
        """
        CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT, a);
        CREATE TRIGGER a AFTER INSERT ON t WHEN new.a < 3 BEGIN INSERT INTO t(a) VALUES (new.a + 10); END;
        INSERT INTO t(a) VALUES (1), (2);
        SELECT * FROM t; SELECT * FROM sqlite_sequence;
        """,
        "1,1\n2,11\n3,2\n4,12\n't',4",
        DisplayName = "An AUTOINCREMENT table filled from its own trigger")]
    public void Execute_Insert_RunsBeforeAndAfterTriggers(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(id INTEGER PRIMARY KEY, a INT, b); INSERT INTO t VALUES (1, 1, 1), (2, 2, 2); CREATE TABLE log(x);
        CREATE TRIGGER b BEFORE UPDATE ON t WHEN old.id = 1 BEGIN INSERT INTO log VALUES ('b' || old.id || old.a || '>' || new.id || new.a || typeof(new.a)); END;
        CREATE TRIGGER a AFTER UPDATE OF A, zz ON t BEGIN INSERT INTO log VALUES ('a' || old.id || old.a || '>' || new.rowid || new.a); END;
        UPDATE t SET a = '9'; UPDATE t SET b = 0; UPDATE t SET a = a WHERE id = 2; UPDATE t SET id = '5' WHERE id = 1;
        SELECT * FROM log; SELECT * FROM t;
        """,
        "'b11>19integer'\n'a11>19'\n'a22>29'\n'b19>19integer'\n'a29>29'\n'b19>59integer'\n2,9,0\n5,9,0",
        DisplayName = "OLD, NEW and WHEN, and UPDATE OF by the names set")]
    [DataRow(
        """
        CREATE TABLE t(id INTEGER PRIMARY KEY, a, b); INSERT INTO t VALUES (1, 1, 1), (2, 2, 2), (3, 3, 3), (4, 4, 4); CREATE TABLE log(x);
        CREATE TRIGGER m BEFORE UPDATE OF a ON t WHEN old.id = 1 BEGIN UPDATE t SET b = 100 WHERE id = 1; DELETE FROM t WHERE id = 3; END;
        CREATE TRIGGER n BEFORE UPDATE OF a ON t WHEN old.id = 2 BEGIN UPDATE t SET id = 20 WHERE id = 2; END;
        CREATE TRIGGER a AFTER UPDATE OF a ON t BEGIN INSERT INTO log VALUES (old.id || ' ' || old.b || ' ' || new.b); END;
        UPDATE t SET a = a + 10 RETURNING *; SELECT * FROM t; SELECT * FROM log;
        """,
        "1,11,100\n4,14,4\n1,11,100\n4,14,4\n20,2,2\n'1 1 100'\n'4 4 4'",
        DisplayName = "Columns not set are read again after a BEFORE trigger, rows moved or deleted are left")]
    [DataRow(
        """
        CREATE TABLE t(a, b); INSERT INTO t VALUES (1, 1), (2, 2), (3, 3); CREATE TABLE s(k, v); INSERT INTO s VALUES (1, 100), (2, 200), (3, 300);
        CREATE TRIGGER a AFTER UPDATE ON t BEGIN UPDATE s SET v = v + 1; UPDATE t SET b = b * 2 WHERE a > new.a; END;
        UPDATE t SET b = b + 1; SELECT * FROM t;
        UPDATE t SET b = (SELECT v FROM s WHERE k = t.a); SELECT * FROM t;
        UPDATE t SET b = (SELECT sum(v) FROM s); SELECT * FROM t;
        UPDATE t SET b = 1; UPDATE t SET b = v FROM s WHERE k = a; SELECT * FROM t;
        """,
        "1,2\n2,5\n3,13\n1,103\n2,204\n3,305\n1,618\n2,618\n3,618\n1,112\n2,212\n3,312",
        DisplayName = "A row changed by the trigger of one before it is read as it is by then, a subquery apart from the row once")]
    [DataRow(
        """
        CREATE TABLE k(p TEXT PRIMARY KEY, v) WITHOUT ROWID; INSERT INTO k VALUES ('a', 1), ('b', 2); CREATE TABLE log(x);
        CREATE TRIGGER b BEFORE UPDATE ON k WHEN old.p = 'a' BEGIN UPDATE k SET p = 'z' WHERE p = 'a'; END;
        CREATE TRIGGER c AFTER UPDATE ON k BEGIN INSERT INTO log VALUES (old.p || new.p || new.v); END;
        UPDATE k SET v = v + 1; SELECT * FROM k; SELECT * FROM log;
        CREATE TRIGGER d BEFORE DELETE ON k BEGIN SELECT old.rowid; END;
        DELETE FROM k;
        """,
        "'b',3\n'z',1\n'az1'\n'bb3'\nerror: no such column: old.rowid",
        DisplayName = "WITHOUT ROWID: a row whose key a trigger changed is left, and there is no rowid")]
    [DataRow(
        """
        CREATE TABLE t(a, b, c AS (a || b) VIRTUAL, d AS (a || 's') STORED); CREATE TABLE log(x);
        CREATE TRIGGER r1 BEFORE UPDATE ON t BEGIN UPDATE t SET b = 'z' WHERE a = new.a; END;
        CREATE TRIGGER r2 AFTER UPDATE ON t BEGIN INSERT INTO log VALUES (old.c || old.d || new.c || new.d); END;
        CREATE TRIGGER r3 BEFORE INSERT ON t BEGIN INSERT INTO log VALUES (new.c || new.d); END;
        INSERT INTO t VALUES ('p', 'q'), ('r', 's'); UPDATE t SET a = a; SELECT * FROM t; SELECT * FROM log;
        CREATE TABLE T1(a INT) STRICT; INSERT INTO t1 VALUES (1); CREATE TRIGGER r4 BEFORE UPDATE ON t1 BEGIN SELECT RAISE(IGNORE); END;
        UPDATE t1 SET a = 'x';
        """,
        "'p','z','pz','ps'\n'r','z','rz','rs'\n'pqps'\n'rsrs'\n'pqpspzps'\n'pqpspzps'\n'rsrsrzrs'\n'rsrsrzrs'\nerror: cannot store TEXT value in INT column T1.a",
        DisplayName = "Generated columns, and a STRICT type before the BEFORE trigger")]
    public void Execute_Update_RunsBeforeAndAfterTriggers(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a, b); INSERT INTO t VALUES (1, 1), (2, 2), (3, 3); CREATE TABLE log(x);
        CREATE TRIGGER b BEFORE DELETE ON t BEGIN UPDATE t SET b = b + 10; INSERT INTO log VALUES ('b' || old.a || old.b); END;
        CREATE TRIGGER a AFTER DELETE ON t WHEN old.a = 1 BEGIN DELETE FROM t WHERE a = 2; INSERT INTO log VALUES ('a' || old.b || (SELECT count(*) FROM t)); END;
        DELETE FROM t RETURNING a, b; SELECT * FROM t; SELECT * FROM log;
        """,
        "1,1\n3,23\n'b11'\n'b212'\n'a11'\n'b323'",
        DisplayName = "OLD, and a row that a trigger deleted first")]
    [DataRow(
        """
        CREATE TABLE t(a); INSERT INTO t VALUES (1), (2), (3); CREATE TABLE log(x);
        CREATE TRIGGER b BEFORE DELETE ON t WHEN old.a = 3 BEGIN DELETE FROM t WHERE a = 3; END;
        CREATE TRIGGER a AFTER DELETE ON t WHEN old.a = 1 BEGIN DELETE FROM t WHERE a = 2; INSERT INTO t(rowid, a) VALUES (2, 'new'); END;
        CREATE TRIGGER l AFTER DELETE ON t BEGIN INSERT INTO log VALUES (old.a); END;
        DELETE FROM t RETURNING a; SELECT * FROM t; SELECT * FROM log;
        """,
        "1\n'new'\n1\n2\n'new'\n3",
        DisplayName = "A row that its own BEFORE trigger deletes is not returned, one put in the place of another is deleted")]
    [DataRow(
        """
        CREATE TABLE p(id INTEGER PRIMARY KEY); CREATE TABLE c(pid); CREATE TABLE log(x); INSERT INTO p VALUES (1), (2), (3); INSERT INTO c VALUES (1), (1), (2), (3);
        CREATE TRIGGER fk AFTER DELETE ON p BEGIN DELETE FROM c WHERE pid = old.id; END;
        CREATE TRIGGER lc AFTER DELETE ON c WHEN (SELECT count(*) FROM c WHERE pid = old.pid) = 0 BEGIN INSERT INTO log SELECT 'gone ' || old.pid; END;
        DELETE FROM p WHERE id < 3; SELECT * FROM c; SELECT * FROM log;
        """,
        "3\n'gone 1'\n'gone 2'",
        DisplayName = "Triggers of other tables run in turn")]
    public void Execute_Delete_RunsBeforeAndAfterTriggers(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE log(x);
        CREATE TRIGGER m1 AFTER INSERT ON t BEGIN INSERT INTO log VALUES ('m1'); END; CREATE TRIGGER m2 AFTER INSERT ON t BEGIN INSERT INTO log VALUES ('m2'); END;
        CREATE TEMP TRIGGER z AFTER INSERT ON t BEGIN INSERT INTO log VALUES ('z'); END; CREATE TRIGGER m3 INSERT ON t BEGIN INSERT INTO log VALUES ('m3'); END;
        INSERT INTO t VALUES (1) RETURNING (SELECT max(x) FROM log WHERE x <> 'z'); SELECT * FROM log;
        """,
        "'m3'\n'm3'\n'z'\n'm2'\n'm1'",
        DisplayName = "The latest made first, those of temp before main's")]
    public void Execute_SeveralTriggers_RunInSqlitesOrder(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE log(x); CREATE TABLE u(k, v); INSERT INTO u VALUES (1, 0), (2, 0); INSERT INTO t VALUES (1), (2), (3);
        CREATE TRIGGER d AFTER DELETE ON t BEGIN INSERT INTO log SELECT old.a || n FROM (SELECT count(*) AS n FROM t WHERE a <> old.a) WHERE n >= (SELECT 0); INSERT INTO log SELECT old.a || 'g' FROM t GROUP BY a HAVING a = old.a + 1 ORDER BY old.a LIMIT old.a; INSERT INTO log WITH z AS (SELECT old.a AS q UNION SELECT 9) SELECT q FROM z; UPDATE u SET v = v + s.b FROM (SELECT old.a AS b) AS s JOIN t ON t.a >= old.a WHERE k = old.a; END;
        DELETE FROM t WHERE a < 3; SELECT * FROM log; SELECT * FROM u;
        """,
        "'12'\n'1g'\n1\n9\n'21'\n'2g'\n2\n9\n1,1\n2,2",
        DisplayName = "In joins, subqueries, groups, ORDER BY, LIMIT, WITH, VALUES, IN and an UPDATE's FROM")]
    [DataRow(
        """
        CREATE TABLE t(a, b); CREATE TABLE new(a); INSERT INTO new VALUES ('tbl'); CREATE TABLE log(x);
        CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO log SELECT new.a FROM new; INSERT INTO log SELECT "new"."a"; INSERT INTO log SELECT NEW.b || [New].A; END;
        INSERT INTO t VALUES (1, 2); SELECT * FROM log; DROP TRIGGER r;
        CREATE TRIGGER r AFTER INSERT ON t WHEN a = 1 BEGIN SELECT 1; END;
        INSERT INTO t VALUES (1, 2);
        DROP TRIGGER r; CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT old.a; END;
        INSERT INTO t VALUES (1, 2);
        DROP TRIGGER r; CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT main.new.a; END;
        INSERT INTO t VALUES (1, 2);
        SELECT count(*) FROM t;
        """,
        "'tbl'\n1\n'21'\nerror: no such column: a\nerror: no such column: old.a\nerror: no such column: main.new.a\n1",
        DisplayName = "A table called new comes first where it is read, and a column needs its OLD or NEW")]
    public void Execute_TriggerStatements_ReadOldAndNewEverywhere(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TABLE log(x); CREATE TEMP TABLE log(x); CREATE TEMP TABLE only(x);
        CREATE TRIGGER m AFTER INSERT ON t BEGIN INSERT INTO log SELECT 'm' || count(*) FROM log; END;
        CREATE TEMP TRIGGER z AFTER INSERT ON t BEGIN INSERT INTO log SELECT 'z' || count(*) FROM log; END;
        WITH log AS (SELECT 5 AS x) INSERT INTO t SELECT x FROM log; SELECT * FROM main.log; SELECT * FROM temp.log;
        CREATE TRIGGER o AFTER INSERT ON t BEGIN INSERT INTO only VALUES (1); END;
        INSERT INTO t VALUES (1);
        DROP TRIGGER o; CREATE TRIGGER o AFTER INSERT ON t BEGIN SELECT * FROM only; END;
        INSERT INTO t VALUES (1);
        DROP TRIGGER o; CREATE TRIGGER o AFTER INSERT ON t BEGIN DELETE FROM sqlite_schema; END;
        INSERT INTO t VALUES (1);
        SELECT count(*) FROM t;
        """,
        "'m0'\n'z0'\nerror: no such table: main.only\nerror: no such table: main.only\nerror: table sqlite_master may not be modified\n1",
        DisplayName = "A trigger of main sees only main, one of temp both, and neither the statement's WITH")]
    public void Execute_NamesInATrigger_AreItsSchemas(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }

    [TestMethod]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TRIGGER r AFTER INSERT ON t BEGIN INSERT INTO t VALUES (new.a + 100); END;
        INSERT INTO t VALUES (1), (2); SELECT * FROM t;
        """,
        "1\n101\n2\n102",
        DisplayName = "By itself")]
    [DataRow(
        """
        CREATE TABLE a(x); CREATE TABLE b(x); CREATE TRIGGER ra AFTER INSERT ON a BEGIN INSERT INTO b VALUES (new.x + 1); END; CREATE TRIGGER rb AFTER INSERT ON b BEGIN INSERT OR IGNORE INTO a VALUES (new.x + 1); END;
        INSERT INTO a VALUES (1); SELECT * FROM a; SELECT * FROM b;
        """,
        "1\n3\n2",
        DisplayName = "By another")]
    [DataRow(
        """
        CREATE TABLE t(a); CREATE TRIGGER r1 AFTER INSERT ON t BEGIN INSERT INTO t VALUES (new.a + 1); END; CREATE TRIGGER r2 AFTER INSERT ON t BEGIN INSERT INTO t VALUES (new.a + 1); END; CREATE TRIGGER r3 AFTER INSERT ON t BEGIN INSERT INTO t VALUES (new.a + 1); END;
        INSERT INTO t VALUES (1); SELECT group_concat(a) FROM t;
        """,
        "'1,2,3,4,3,4,2,3,4,3,4,2,3,4,3,4'",
        DisplayName = "Three on one table")]
    public void Execute_TriggerThatIsRunning_IsNotFiredAgain(string script, string transcript)
    {
        Assert.AreEqual(transcript, Run(NewDatabaseWithEveryStage(), script));
    }
}
