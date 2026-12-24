using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// WITHOUT ROWID tables (sqlite.org <c>withoutrowid.html</c>; ADR-0364): each script's transcript, and each message, was observed
/// from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlWithoutRowIdTests
{
    [TestMethod]
    [DataRow("a) WITHOUT ROWID", "PRIMARY KEY missing on table t")]
    [DataRow("a, UNIQUE(a)) WITHOUT ROWID", "PRIMARY KEY missing on table t")]
    [DataRow("a CHECK(zz)) WITHOUT ROWID", "PRIMARY KEY missing on table t")]
    [DataRow("a INT) WITHOUT ROWID, STRICT", "PRIMARY KEY missing on table t")]
    [DataRow("a FOO PRIMARY KEY) STRICT, WITHOUT ROWID", "unknown datatype for t.a: \"FOO\"")]
    [DataRow("a INTEGER PRIMARY KEY AUTOINCREMENT) WITHOUT ROWID", "AUTOINCREMENT not allowed on WITHOUT ROWID tables")]
    [DataRow("a TEXT PRIMARY KEY AUTOINCREMENT) WITHOUT ROWID", "AUTOINCREMENT is only allowed on an INTEGER PRIMARY KEY")]
    [DataRow("a, a) WITHOUT ROWID", "duplicate column name: a")]
    [DataRow("a, PRIMARY KEY(b)) WITHOUT ROWID", "no such column: b")]
    [DataRow("a, PRIMARY KEY(a COLLATE zz)) WITHOUT ROWID", "no such collation sequence: zz")]
    [DataRow("a, PRIMARY KEY(a+1)) WITHOUT ROWID", "expressions prohibited in PRIMARY KEY and UNIQUE constraints")]
    [DataRow("a PRIMARY KEY, b PRIMARY KEY) WITHOUT ROWID", "table \"t\" has more than one primary key")]
    [DataRow("a, b AS (a) PRIMARY KEY) WITHOUT ROWID", "generated columns cannot be part of the PRIMARY KEY")]
    [DataRow("a PRIMARY KEY CHECK(rowid > 1)) WITHOUT ROWID", "no such column: rowid")]
    [DataRow("a PRIMARY KEY, b AS (oid)) WITHOUT ROWID", "no such column: oid")]
    [DataRow("a UNIQUE ON CONFLICT IGNORE, PRIMARY KEY(a) ON CONFLICT FAIL) WITHOUT ROWID", "conflicting ON CONFLICT clauses specified")]
    [DataRow("a PRIMARY KEY) WITHOUT rowids", "unknown table option: rowids")]
    public void Create_TableThatIsNotAllowed_IsRefusedAndNotMade(string columns, string expected)
    {
        SqlStatementExecutor database = NewDatabase();

        string error = ErrorOf(database, $"CREATE TABLE t({columns}");

        Assert.AreEqual(expected, error);
        Assert.IsEmpty(database.Catalogue.MainObjects);
    }

    [TestMethod]
    public void Create_Constraints_ListsNoIndexForThePrimaryKeyButCountsIt() =>
        AssertTranscript(
            """
            CREATE TABLE t(a UNIQUE, b, c, PRIMARY KEY(b, c), UNIQUE(c)) WITHOUT ROWID;
            CREATE TABLE u(a INTEGER PRIMARY KEY, b UNIQUE, c UNIQUE) WITHOUT ROWID;
            CREATE TABLE v(a, b, UNIQUE(b DESC), PRIMARY KEY(b)) WITHOUT ROWID;
            CREATE TABLE w(a, b, PRIMARY KEY(a, b, a), UNIQUE(a, b), UNIQUE(a, b, a)) WITHOUT ROWID;
            SELECT type, name, tbl_name, sql FROM sqlite_schema;
            DROP INDEX sqlite_autoindex_t_2;
            DROP INDEX sqlite_autoindex_u_3;
            DROP INDEX sqlite_autoindex_u_4;
            INSERT INTO v VALUES(1,1),(2,2),(1,3);
            SELECT * FROM v;
            DROP TABLE t; DROP TABLE u; DROP TABLE v; DROP TABLE w;
            SELECT name FROM sqlite_schema;
            """,
            """
            'table','t','t','CREATE TABLE t(a UNIQUE, b, c, PRIMARY KEY(b, c), UNIQUE(c)) WITHOUT ROWID'
            'index','sqlite_autoindex_t_1','t',NULL
            'index','sqlite_autoindex_t_3','t',NULL
            'table','u','u','CREATE TABLE u(a INTEGER PRIMARY KEY, b UNIQUE, c UNIQUE) WITHOUT ROWID'
            'index','sqlite_autoindex_u_1','u',NULL
            'index','sqlite_autoindex_u_2','u',NULL
            'table','v','v','CREATE TABLE v(a, b, UNIQUE(b DESC), PRIMARY KEY(b)) WITHOUT ROWID'
            'table','w','w','CREATE TABLE w(a, b, PRIMARY KEY(a, b, a), UNIQUE(a, b), UNIQUE(a, b, a)) WITHOUT ROWID'
            'index','sqlite_autoindex_w_2','w',NULL
            error: index associated with UNIQUE or PRIMARY KEY constraint cannot be dropped
            error: index associated with UNIQUE or PRIMARY KEY constraint cannot be dropped
            error: no such index: sqlite_autoindex_u_4
            1,3
            2,2
            1,1
            """);

    [TestMethod]
    public void Run_NameOfTheRowId_IsNoColumnUnlessOneIsNamedSo() =>
        AssertTranscript(
            """
            CREATE TABLE t(a PRIMARY KEY, b) WITHOUT ROWID; INSERT INTO t VALUES(1,2);
            SELECT rowid FROM t;
            SELECT t.oid FROM t;
            SELECT * FROM t WHERE _rowid_ = 1;
            SELECT * FROM t ORDER BY RowId;
            INSERT INTO t(rowid, a) VALUES(1, 2);
            INSERT INTO t VALUES(3, 4) RETURNING rowid;
            UPDATE t SET rowid = 1;
            UPDATE t SET b = oid;
            UPDATE t SET b = 1 WHERE rowid = 1;
            UPDATE t SET b = 1 RETURNING rowid;
            UPDATE t SET b = t.rowid FROM (SELECT 1);
            DELETE FROM t WHERE rowid = 1;
            INSERT INTO t VALUES(1, 2) ON CONFLICT(rowid) DO NOTHING;
            INSERT INTO t VALUES(1, 2) ON CONFLICT(a) DO UPDATE SET b = excluded.rowid;
            CREATE INDEX i ON t(rowid);
            CREATE INDEX i ON t(a) WHERE oid > 1;
            CREATE VIEW v AS SELECT * FROM t; SELECT rowid FROM v;
            CREATE TABLE r(x); INSERT INTO r VALUES(7);
            SELECT (SELECT rowid FROM t LIMIT 1) FROM r;
            SELECT * FROM t;
            CREATE TABLE n(rowid PRIMARY KEY, oid) WITHOUT ROWID; INSERT INTO n VALUES(5, 6);
            SELECT rowid, oid FROM n;
            SELECT _rowid_ FROM n;
            """,
            """
            error: no such column: rowid
            error: no such column: t.oid
            error: no such column: _rowid_
            error: no such column: RowId
            error: table t has no column named rowid
            error: no such column: rowid
            error: no such column: rowid
            error: no such column: oid
            error: no such column: rowid
            error: no such column: rowid
            error: no such column: t.rowid
            error: no such column: rowid
            error: no such column: rowid
            error: no such column: excluded.rowid
            error: no such column: rowid
            error: no such column: oid
            error: no such column: rowid
            1
            1,2
            5,6
            error: no such column: _rowid_
            """);

    [TestMethod]
    public void Select_RowsInAnyOrder_AreScannedInTheKeysOrder() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b, c TEXT COLLATE NOCASE, PRIMARY KEY(c, a DESC)) WITHOUT ROWID;
            INSERT INTO t VALUES(1,1,'b'),(2,2,'B'),(3,3,'a'),(1,4,x'00'),(2.5,5,'b'),('x',6,'b'),(0,7,9);
            SELECT * FROM t;
            DELETE FROM t WHERE a = 2;
            INSERT INTO t VALUES(2, 8, 'b'), (9, 9, 'A');
            SELECT * FROM t;
            UPDATE t SET c = 'z' WHERE a = 9;
            UPDATE t SET a = 100 WHERE b = 7;
            SELECT * FROM t;
            """,
            """
            0,7,'9'
            3,3,'a'
            'x',6,'b'
            2.5,5,'b'
            2,2,'B'
            1,1,'b'
            1,4,X'00'
            0,7,'9'
            9,9,'A'
            3,3,'a'
            'x',6,'b'
            2.5,5,'b'
            2,8,'b'
            1,1,'b'
            1,4,X'00'
            100,7,'9'
            3,3,'a'
            'x',6,'b'
            2.5,5,'b'
            2,8,'b'
            1,1,'b'
            9,9,'z'
            1,4,X'00'
            """);

    [TestMethod]
    public void Run_KeysEqualUnderTheirCollations_AreOneRow() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b, c, PRIMARY KEY(b COLLATE NOCASE, a)) WITHOUT ROWID;
            INSERT INTO t VALUES(1, 'x', 1);
            INSERT INTO t VALUES(1.0, 'X', 2);
            INSERT INTO t VALUES('1', 'X', 3);
            UPDATE t SET b = 'X', a = 1.0 WHERE c = 1;
            INSERT OR REPLACE INTO t VALUES(1, 'x', 4);
            SELECT * FROM t;
            """,
            """
            error: UNIQUE constraint failed: t.b, t.a
            1,'x',4
            '1','X',3
            """);

    [TestMethod]
    public void Insert_IntegerPrimaryKey_IsNotFilledInAndTakesAnyType() =>
        AssertTranscript(
            """
            CREATE TABLE t(a INTEGER PRIMARY KEY, b) WITHOUT ROWID;
            INSERT INTO t(b) VALUES(1);
            INSERT INTO t VALUES(NULL, 1);
            INSERT INTO t VALUES('x', 1), ('12', 2), (2.5, 3), (3.0, 4), (x'01', 5);
            SELECT * FROM t;
            UPDATE t SET a = NULL WHERE b = 1;
            INSERT OR IGNORE INTO t VALUES(NULL, 9);
            INSERT OR REPLACE INTO t VALUES(NULL, 9);
            SELECT count(*) FROM t;
            CREATE TABLE d(a INTEGER PRIMARY KEY DEFAULT 5, b) WITHOUT ROWID;
            INSERT INTO d(b) VALUES(1);
            INSERT OR REPLACE INTO d VALUES(NULL, 2) RETURNING *;
            """,
            """
            error: NOT NULL constraint failed: t.a
            error: NOT NULL constraint failed: t.a
            2.5,3
            3,4
            12,2
            'x',1
            X'01',5
            error: NOT NULL constraint failed: t.a
            error: NOT NULL constraint failed: t.a
            5
            5,2
            """);

    [TestMethod]
    public void Insert_NullInTheKey_BreaksNotNullWhateverTheKeysOnConflict() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b NOT NULL ON CONFLICT IGNORE, c, d UNIQUE, PRIMARY KEY(c, b, a) ON CONFLICT REPLACE) WITHOUT ROWID;
            INSERT INTO t VALUES(NULL, NULL, 1, 1);
            INSERT INTO t VALUES(1, NULL, 1, 1);
            INSERT INTO t VALUES(1, 1, NULL, 1);
            INSERT INTO t VALUES(1, 1, 1, NULL), (1, 2, 1, NULL);
            SELECT * FROM t;
            """,
            """
            error: NOT NULL constraint failed: t.a
            error: NOT NULL constraint failed: t.c
            1,1,1,NULL
            1,2,1,NULL
            """);

    [TestMethod]
    public void Insert_KeyThatIsTaken_IsHandledByEachResolution() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b, c UNIQUE, PRIMARY KEY(b, a)) WITHOUT ROWID;
            INSERT INTO t VALUES(1, 1, 'x'), (2, 1, 'y'), (3, 1, 'z');
            INSERT INTO t VALUES(1, 1, 'q');
            INSERT INTO t VALUES(9, 9, 'x');
            INSERT INTO t VALUES(1, 1, 'y');
            INSERT OR IGNORE INTO t VALUES(1, 1, 'q'), (4, 1, 'w') RETURNING *;
            INSERT OR FAIL INTO t VALUES(5, 1, 'v'), (1, 1, 'u');
            SELECT * FROM t;
            INSERT OR REPLACE INTO t VALUES(1, 1, 'y') RETURNING *;
            SELECT * FROM t;
            REPLACE INTO t SELECT a + 1, b, c || a FROM t;
            SELECT * FROM t;
            """,
            """
            error: UNIQUE constraint failed: t.b, t.a
            error: UNIQUE constraint failed: t.c
            error: UNIQUE constraint failed: t.b, t.a
            4,1,'w'
            error: UNIQUE constraint failed: t.b, t.a
            1,1,'x'
            2,1,'y'
            3,1,'z'
            4,1,'w'
            5,1,'v'
            1,1,'y'
            1,1,'y'
            3,1,'z'
            4,1,'w'
            5,1,'v'
            1,1,'y'
            2,1,'y1'
            3,1,'z'
            4,1,'z3'
            5,1,'w4'
            6,1,'v5'
            """);

    [TestMethod]
    public void Insert_KeysOwnOnConflict_IsUsed() =>
        AssertTranscript(
            """
            CREATE TABLE r(a PRIMARY KEY ON CONFLICT REPLACE, b UNIQUE) WITHOUT ROWID;
            INSERT INTO r VALUES(1, 1), (2, 2), (1, 3);
            SELECT * FROM r;
            INSERT INTO r VALUES(1, 2);
            CREATE TABLE i(a PRIMARY KEY ON CONFLICT IGNORE, b) WITHOUT ROWID;
            INSERT INTO i VALUES(1, 1), (1, 2), (2, 3);
            SELECT * FROM i;
            """,
            """
            1,3
            2,2
            error: UNIQUE constraint failed: r.b
            1,1
            2,3
            """);

    [TestMethod]
    public void Update_KeysOfSeveralRows_ChecksRowByRowInTheKeysOrder() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b, PRIMARY KEY(a)) WITHOUT ROWID;
            INSERT INTO t VALUES(1, 'x'), (2, 'y'), (3, 'z'), (5, 'e');
            UPDATE t SET a = a + 1;
            UPDATE t SET a = a - 1;
            SELECT * FROM t;
            UPDATE t SET a = a + 1 WHERE a >= 2;
            UPDATE t SET a = -a RETURNING *;
            SELECT * FROM t;
            UPDATE OR IGNORE t SET a = a + 1;
            SELECT * FROM t;
            UPDATE OR FAIL t SET a = -4, b = 'f' WHERE a > -4;
            SELECT * FROM t;
            UPDATE t SET a = NULL;
            UPDATE t SET (b, a) = (a, b);
            SELECT * FROM t;
            """,
            """
            error: UNIQUE constraint failed: t.a
            0,'x'
            1,'y'
            2,'z'
            4,'e'
            0,'x'
            -1,'y'
            -3,'z'
            -5,'e'
            -5,'e'
            -3,'z'
            -1,'y'
            0,'x'
            -4,'e'
            -2,'z'
            -1,'y'
            1,'x'
            error: UNIQUE constraint failed: t.a
            -4,'e'
            -2,'z'
            -1,'y'
            1,'x'
            error: NOT NULL constraint failed: t.a
            'e',-4
            'x',1
            'y',-1
            'z',-2
            """);

    [TestMethod]
    public void Update_OrReplaceMovesARowToALaterOnesKey_ChangesItAgain() =>
        AssertTranscript(
            """
            CREATE TABLE t(a PRIMARY KEY, b) WITHOUT ROWID;
            INSERT INTO t VALUES(1, 'a'), (2, 'b'), (3, 'c'), (5, 'e');
            UPDATE OR REPLACE t SET a = a + 1, b = b || a RETURNING *;
            SELECT * FROM t;
            CREATE TABLE r(a INTEGER PRIMARY KEY, b);
            INSERT INTO r VALUES(1, 'a'), (2, 'b'), (3, 'c'), (5, 'e');
            UPDATE OR REPLACE r SET a = a + 1, b = b || a RETURNING *;
            SELECT * FROM r;
            CREATE TABLE f(a PRIMARY KEY, b, c) WITHOUT ROWID;
            INSERT INTO f VALUES(1, 'a', 'm'), (2, 'b', 'n'), (3, 'c', 'o');
            UPDATE OR REPLACE f SET a = f.a + 1, b = f.b || o.x FROM (SELECT 7 AS x) AS o RETURNING *;
            SELECT * FROM f;
            CREATE TABLE g(a PRIMARY KEY, b UNIQUE) WITHOUT ROWID;
            INSERT INTO g VALUES(1, 1), (2, 2), (3, 3);
            UPDATE OR REPLACE g SET b = 3 WHERE a = 1 OR a = 3;
            SELECT * FROM g;
            UPDATE OR REPLACE g SET b = 9;
            SELECT * FROM g;
            """,
            """
            2,'a1'
            3,'a12'
            4,'a123'
            6,'e5'
            4,'a123'
            6,'e5'
            2,'a1'
            3,'a12'
            4,'a123'
            6,'e5'
            4,'a123'
            6,'e5'
            2,'a7','m'
            3,'b7','m'
            4,'c7','m'
            4,'c7','m'
            1,3
            2,2
            2,9
            """);

    [TestMethod]
    public void Insert_OnConflictOfTheKey_UpdatesTheRow() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b, c, PRIMARY KEY(b, a)) WITHOUT ROWID;
            INSERT INTO t VALUES(1, 1, 1) ON CONFLICT(a, b) DO UPDATE SET c = 0;
            INSERT INTO t VALUES(1, 1, 2), (2, 1, 3) ON CONFLICT(a, b) DO UPDATE SET c = c + excluded.c RETURNING *;
            INSERT INTO t VALUES(1, 1, 9) ON CONFLICT DO NOTHING RETURNING *;
            INSERT INTO t VALUES(1, 1, 9) ON CONFLICT(b) DO NOTHING;
            INSERT INTO t VALUES(1, 1, 9) ON CONFLICT(a, b) DO UPDATE SET a = 2;
            INSERT INTO t VALUES(1, 1, 9) ON CONFLICT(a, b) DO UPDATE SET a = NULL;
            INSERT INTO t VALUES(1, 1, 9) ON CONFLICT(b, a) DO UPDATE SET a = 0, c = 7 WHERE c = 3 RETURNING *;
            SELECT * FROM t;
            INSERT INTO t VALUES(NULL, 1, 1) ON CONFLICT DO NOTHING;
            CREATE TABLE p(a PRIMARY KEY, b UNIQUE) WITHOUT ROWID;
            INSERT INTO p VALUES(1, 1), (2, 2);
            INSERT INTO p VALUES(1, 2) ON CONFLICT(a) DO UPDATE SET b = 'a' ON CONFLICT(b) DO UPDATE SET b = 'b';
            SELECT * FROM p;
            """,
            """
            1,1,3
            2,1,3
            error: ON CONFLICT clause does not match any PRIMARY KEY or UNIQUE constraint
            error: UNIQUE constraint failed: t.b, t.a
            error: NOT NULL constraint failed: t.a
            0,1,7
            0,1,7
            2,1,3
            error: NOT NULL constraint failed: t.a
            1,'a'
            2,2
            """);

    [TestMethod]
    public void Insert_OnConflictTargetOfTwoIndexes_MeansTheOneCheckedFirst() =>
        AssertTranscript(
            """
            CREATE TABLE a(c PRIMARY KEY, d, UNIQUE(c COLLATE NOCASE)) WITHOUT ROWID;
            INSERT INTO a VALUES('x', 1);
            INSERT INTO a VALUES('X', 2) ON CONFLICT(c) DO UPDATE SET d = 5;
            SELECT * FROM a;
            CREATE TABLE b(c, d, UNIQUE(c COLLATE NOCASE), PRIMARY KEY(c)) WITHOUT ROWID;
            INSERT INTO b VALUES('x', 1);
            INSERT INTO b VALUES('X', 2) ON CONFLICT(c) DO UPDATE SET d = 5;
            CREATE TABLE r(c, d, UNIQUE(c COLLATE NOCASE), UNIQUE(c));
            INSERT INTO r VALUES('x', 1);
            INSERT INTO r VALUES('X', 2) ON CONFLICT(c) DO UPDATE SET d = 5;
            """,
            """
            'x',5
            error: UNIQUE constraint failed: b.c
            error: UNIQUE constraint failed: r.c
            """);

    [TestMethod]
    public void Insert_SelectFromTheTableItself_ReadsBeforeItWrites() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b, PRIMARY KEY(b DESC, a)) WITHOUT ROWID;
            INSERT INTO t VALUES(1, 1), (2, 2);
            INSERT INTO t SELECT a + 10, b FROM t;
            INSERT INTO t SELECT a + 1, b FROM t;
            SELECT * FROM t;
            DELETE FROM t WHERE a > (SELECT min(a) FROM t) RETURNING *;
            SELECT * FROM t;
            DELETE FROM t;
            SELECT count(*) FROM t;
            """,
            """
            2,2
            3,2
            12,2
            13,2
            1,1
            2,1
            11,1
            12,1
            2,2
            3,2
            12,2
            13,2
            2,1
            11,1
            12,1
            1,1
            0
            """);

    [TestMethod]
    public void Update_From_FindsRowsByTheirKeys() =>
        AssertTranscript(
            """
            CREATE TABLE t(k, v, PRIMARY KEY(k)) WITHOUT ROWID; CREATE TABLE s(k, v);
            INSERT INTO t VALUES(3, 'c'), (1, 'a'), (2, 'b'); INSERT INTO s VALUES(2, 'B'), (1, 'A'), (9, 'N');
            UPDATE t SET v = s.v FROM s WHERE s.k = t.k RETURNING *;
            UPDATE t SET k = s.v FROM s WHERE s.k = t.k;
            SELECT * FROM t;
            """,
            """
            1,'A'
            2,'B'
            3,'c'
            'A','A'
            'B','B'
            """);

    [TestMethod]
    public void Run_StrictTypesAndGeneratedColumns_HoldForTheTable() =>
        AssertTranscript(
            """
            CREATE TABLE t(g AS (b || '!'), b TEXT, k INT, s TEXT AS (k * 2) STORED, x ANY, PRIMARY KEY(k, b), UNIQUE(g)) WITHOUT ROWID;
            INSERT INTO t VALUES('q', 2, 1), ('p', 2, 1.0), ('z', 1, '1');
            SELECT * FROM t;
            UPDATE t SET k = 3 WHERE b = 'q' RETURNING *;
            INSERT INTO t VALUES('q', 7, 1);
            SELECT * FROM t;
            CREATE TABLE u(v INT, k INT, a ANY, PRIMARY KEY(a, k)) STRICT, WITHOUT ROWID;
            INSERT INTO u VALUES('x', 1, 1);
            INSERT INTO u VALUES(1, 'x', 1);
            INSERT INTO u VALUES('x', NULL, 1);
            INSERT INTO u VALUES('1', '2', '03'), (2, 1, 3);
            INSERT INTO u VALUES('x', 1, 3) ON CONFLICT(a, k) DO NOTHING;
            SELECT * FROM u;
            """,
            """
            'z!','z',1,'2',1
            'p!','p',2,'4',1
            'q!','q',2,'4',1
            'q!','q',3,'6',1
            error: UNIQUE constraint failed: t.g
            'z!','z',1,'2',1
            'p!','p',2,'4',1
            'q!','q',3,'6',1
            error: cannot store TEXT value in INT column u.v
            error: cannot store TEXT value in INT column u.k
            error: NOT NULL constraint failed: u.k
            error: cannot store TEXT value in INT column u.v
            2,1,3
            1,2,'03'
            """);

    [TestMethod]
    public void Create_IndexesOnATableWithRows_HoldTheRows() =>
        AssertTranscript(
            """
            CREATE TABLE t(a, b, c DEFAULT 5, d AS (b + c), PRIMARY KEY(b)) WITHOUT ROWID; INSERT INTO t(a, b) VALUES(1, 2), (1, 1);
            CREATE UNIQUE INDEX i ON t(a);
            CREATE UNIQUE INDEX i ON t(d);
            SELECT * FROM t;
            INSERT INTO t VALUES(1, 7, 0);
            DROP INDEX i;
            INSERT INTO t VALUES(1, 7, 0);
            SELECT count(*) FROM t;
            """,
            """
            error: UNIQUE constraint failed: t.a
            1,1,5,6
            1,2,5,7
            error: UNIQUE constraint failed: t.d
            3
            """);

    [TestMethod]
    public void Rollback_ChangedKeys_PutsTheRowsBackInOrder() =>
        AssertTranscript(
            """
            CREATE TABLE t(a PRIMARY KEY, b) WITHOUT ROWID; INSERT INTO t VALUES(2, 1), (1, 2);
            BEGIN; UPDATE t SET a = a + 5; DELETE FROM t WHERE a = 6; INSERT INTO t VALUES(0, 0);
            SELECT * FROM t;
            ROLLBACK; SELECT * FROM t;
            INSERT INTO t VALUES(3, 3), (2, 2);
            SELECT * FROM t;
            CREATE TEMP TABLE w(a, PRIMARY KEY(a DESC)) WITHOUT ROWID; INSERT INTO w VALUES(1), (2); SELECT * FROM temp.w;
            """,
            """
            0,0
            7,1
            1,2
            2,1
            error: UNIQUE constraint failed: t.a
            1,2
            2,1
            2
            1
            """);

    private static void AssertTranscript(string sql, string expected) =>
        Assert.AreEqual(expected.ReplaceLineEndings("\n"), Run(NewDatabaseWithEveryStage(), sql));
}
