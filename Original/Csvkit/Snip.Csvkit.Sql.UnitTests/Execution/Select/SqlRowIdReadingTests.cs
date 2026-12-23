using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.UnitTests.Execution.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// The rowid in a SELECT, by its names <c>rowid</c>, <c>oid</c> and <c>_rowid_</c> (<c>lang_createtable.html</c> 3.5,
/// <c>rowidtable.html</c>, SQLite 3.50.4). Every header, row and message was observed from the sqlite3 3.50.4 shell over
/// <see cref="Tables"/>, in <c>.headers on</c> and <c>.mode quote</c>, with <c>.dbconfig dqs_dml on</c> as CPython's build has it.
/// </summary>
[TestClass]
public sealed class SqlRowIdReadingTests
{
    private const string Tables = """
        CREATE TABLE t(a, b); INSERT INTO t(rowid, a, b) VALUES(-5,'x',1),(3,'y',2),(9223372036854775807,'x',3);
        CREATE TABLE u(c, d); INSERT INTO u(rowid, c, d) VALUES(3,'y','p'),(4,'z','q');
        CREATE TABLE k(Id INTEGER PRIMARY KEY, v); INSERT INTO k VALUES(2,'two'),(7,'seven'),(-1,'neg');
        CREATE TABLE r(rowid TEXT, z); INSERT INTO r VALUES('real','q'),('fake','p');
        CREATE TABLE o(oid, z); INSERT INTO o VALUES('OO','q'),('PP','p');
        CREATE TABLE allr(rowid, oid, _rowid_); INSERT INTO allr VALUES(10,20,30);
        CREATE TABLE e(a);
        CREATE VIEW vw AS SELECT a, b FROM t;
        CREATE VIEW vr AS SELECT rowid, a FROM t;
        CREATE VIEW vk AS SELECT rowid, v FROM k;
        CREATE VIEW vo AS SELECT oid, a FROM t;
        CREATE VIEW vagg AS SELECT a, count(*) AS n FROM t GROUP BY a;
        """;

    [TestMethod]
    [DataRow("SELECT rowid, oid, _rowid_, a FROM t", "'rowid','rowid','rowid','a'\n-5,-5,-5,'x'\n3,3,3,'y'\n9223372036854775807,9223372036854775807,9223372036854775807,'x'")]
    [DataRow("SELECT ROWID, Oid, _RowId_ FROM t WHERE rowid=3", "'rowid','rowid','rowid'\n3,3,3")]
    [DataRow("SELECT t.rowid, t.oid, t._rowid_, main.t.ROWID FROM t WHERE t.oid=3", "'rowid','rowid','rowid','rowid'\n3,3,3,3")]
    [DataRow("SELECT main.x.rowid, x.oid FROM t AS x WHERE x._rowid_=3", "'rowid','rowid'\n3,3")]
    [DataRow("SELECT \"ROWID\", [oid], `_rowid_`, t.\"rowid\", 'rowid' FROM t WHERE \"rowid\"=3", "'rowid','rowid','rowid','rowid','''rowid'''\n3,3,3,3,'rowid'")]
    [DataRow("SELECT a FROM t WHERE rowid > 0 ORDER BY rowid DESC", "'a'\n'x'\n'y'")]
    [DataRow("SELECT a FROM t ORDER BY -t.oid", "'a'\n'x'\n'y'\n'x'")]
    [DataRow("SELECT rowid AS q, +rowid, rowid+1, (rowid) FROM t WHERE rowid=3", "'q','+rowid','rowid+1','rowid'\n3,3,4,3")]
    [DataRow("SELECT rowid, oid, _rowid_, * FROM k", "'Id','Id','Id','Id','v'\n-1,-1,-1,-1,'neg'\n2,2,2,2,'two'\n7,7,7,7,'seven'")]
    [DataRow("SELECT k.ROWID, rowid AS q, +rowid FROM k ORDER BY oid DESC", "'Id','q','+rowid'\n7,7,7\n2,2,2\n-1,-1,-1")]
    [DataRow("SELECT * FROM t", "'a','b'\n'x',1\n'y',2\n'x',3")]
    [DataRow("SELECT t.*, rowid FROM t", "'a','b','rowid'\n'x',1,-5\n'y',2,3\n'x',3,9223372036854775807")]
    [DataRow("SELECT rowid = '3', rowid || '', typeof(rowid) FROM t", "'rowid = ''3''','rowid || ''''','typeof(rowid)'\n0,'-5','integer'\n1,'3','integer'\n0,'9223372036854775807','integer'")]
    [DataRow("SELECT rowid FROM t WHERE rowid IN ('3', 4)", "'rowid'\n3")]
    [DataRow("SELECT CASE rowid WHEN 3 THEN 'three' ELSE a END FROM t", "'CASE rowid WHEN 3 THEN ''three'' ELSE a END'\n'x'\n'three'\n'x'")]
    [DataRow("SELECT count(rowid), rowid FROM e", "'count(rowid)','rowid'\n0,NULL")]
    [DataRow("CREATE TABLE d(id INTEGER PRIMARY KEY DESC, z); INSERT INTO d VALUES(9,8); SELECT rowid, id FROM d", "'rowid','id'\n1,9")]
    [DataRow("CREATE TABLE d(z INTEGER PRIMARY KEY COLLATE nocase); INSERT INTO d VALUES(9); SELECT * FROM (SELECT rowid FROM d UNION SELECT 'a') UNION SELECT 'A'", "'rowid'\n9\n'A'\n'a'")]
    [DataRow("DELETE FROM t WHERE rowid = 3; SELECT rowid FROM t", "'rowid'\n-5\n9223372036854775807")]
    [DataRow("CREATE TABLE n AS SELECT rowid, a FROM t; SELECT rowid, oid FROM n", "'rowid','rowid'\n-5,1\n3,2\n9223372036854775807,3")]
    [DataRow("CREATE TABLE n AS SELECT rowid, oid FROM k; SELECT * FROM n", "'Id','Id:1'\n-1,-1\n2,2\n7,7")]
    [DataRow("CREATE TEMP TABLE t(z); INSERT INTO t VALUES(1); SELECT rowid, z, (SELECT max(rowid) FROM main.t) FROM t", "'rowid','z','(SELECT max(rowid) FROM main.t)'\n1,1,9223372036854775807")]
    [DataRow("DROP TABLE u; CREATE TABLE u2(q UNIQUE); SELECT rowid, name FROM sqlite_schema WHERE oid < 5 OR rowid > 9", "'rowid','name'\n1,'t'\n3,'k'\n4,'r'\n10,'vk'\n11,'vo'\n12,'vagg'\n13,'u2'\n14,'sqlite_autoindex_u2_1'")]
    public void Execute_RowIdNames_ReadTheRowId(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT rowid, oid, _rowid_ FROM r", "'rowid','rowid','rowid'\n'real',1,1\n'fake',2,2")]
    [DataRow("SELECT rowid, oid, _rowid_ FROM o", "'rowid','oid','rowid'\n1,'OO',1\n2,'PP',2")]
    [DataRow("SELECT rowid, oid, _rowid_ FROM allr", "'rowid','oid','_rowid_'\n10,20,30")]
    [DataRow("CREATE TABLE d(oid INTEGER PRIMARY KEY, rowid); INSERT INTO d VALUES(9,8); SELECT rowid, oid, _rowid_ FROM d", "'rowid','oid','oid'\n8,9,9")]
    [DataRow("CREATE TABLE d(oid INT, z INTEGER PRIMARY KEY); INSERT INTO d VALUES(9,8); SELECT rowid, oid, _rowid_ FROM d", "'z','oid','z'\n8,9,8")]
    [DataRow("SELECT rowid FROM t, r WHERE t.rowid=3", "'rowid'\n'real'\n'fake'")]
    [DataRow("SELECT x.rowid FROM t x, r x WHERE a='y'", "'rowid'\n'real'\n'fake'")]
    [DataRow("SELECT a AS rowid FROM t ORDER BY rowid", "'rowid'\n'x'\n'x'\n'y'")]
    [DataRow("SELECT a AS rowid FROM t WHERE rowid = 3", "'rowid'\n'y'")]
    [DataRow("SELECT b AS oid FROM t ORDER BY -oid", "'oid'\n3\n2\n1")]
    [DataRow("SELECT b%2 AS oid, count(*) FROM t GROUP BY oid", "'oid','count(*)'\n1,1\n0,1\n1,1")]
    public void Execute_ColumnOfThatName_WinsOverTheRowId(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT t.rowid, u.rowid FROM t, u", "'rowid','rowid'\n-5,3\n-5,4\n3,3\n3,4\n9223372036854775807,3\n9223372036854775807,4")]
    [DataRow("SELECT a, u.rowid, t.rowid FROM t LEFT JOIN u ON u.rowid = t.rowid", "'a','rowid','rowid'\n'x',NULL,-5\n'y',3,3\n'x',NULL,9223372036854775807")]
    [DataRow("SELECT t.rowid, u.rowid, u.oid IS NULL FROM u LEFT JOIN t ON t.a = u.c", "'rowid','rowid','u.oid IS NULL'\n3,3,0\nNULL,4,0")]
    [DataRow("SELECT t.rowid, u.rowid FROM t RIGHT JOIN u ON t.rowid=u.rowid", "'rowid','rowid'\n3,3\nNULL,4")]
    [DataRow("SELECT t.rowid, u.rowid FROM t FULL JOIN u ON t.rowid=u.rowid", "'rowid','rowid'\n-5,NULL\n3,3\n9223372036854775807,NULL\nNULL,4")]
    [DataRow("SELECT k.rowid, Id FROM k RIGHT JOIN (SELECT 2 AS Id UNION SELECT 9) q USING(Id)", "'Id','Id'\n2,2\nNULL,9")]
    [DataRow("SELECT rowid FROM t, (SELECT 1 AS q)", "'rowid'\n-5\n3\n9223372036854775807")]
    [DataRow("SELECT rowid FROM u, vw WHERE vw.b = 1", "'rowid'\n3\n4")]
    [DataRow("SELECT t.rowid FROM (t JOIN u ON t.rowid=u.rowid)", "'rowid'\n3")]
    public void Execute_Join_ReadsEachTablesRowId(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT rowid FROM (SELECT rowid FROM t)", "'rowid'\n-5\n3\n9223372036854775807")]
    [DataRow("SELECT * FROM (SELECT rowid, v FROM k)", "'rowid','v'\n-1,'neg'\n2,'two'\n7,'seven'")]
    [DataRow("SELECT * FROM (SELECT oid, OID, _rowid_ FROM t)", "'oid','OID:1','_rowid_'\n-5,-5,-5\n3,3,3\n9223372036854775807,9223372036854775807,9223372036854775807")]
    [DataRow("SELECT * FROM (SELECT rowid COLLATE nocase, main.t.oid FROM t LIMIT 1)", "'rowid','oid'\n-5,-5")]
    [DataRow("SELECT * FROM (SELECT rowid FROM t) WHERE rowid = '3'", "'rowid'\n3")]
    [DataRow("SELECT \"rowid\" FROM (SELECT a FROM t) LIMIT 1", "'\"rowid\"'\n'rowid'")]
    [DataRow("SELECT rowid, * FROM vr", "'rowid','rowid','a'\n-5,-5,'x'\n3,3,'y'\n9223372036854775807,9223372036854775807,'x'")]
    [DataRow("SELECT * FROM vk", "'Id','v'\n-1,'neg'\n2,'two'\n7,'seven'")]
    [DataRow("SELECT * FROM vo", "'rowid','a'\n-5,'x'\n3,'y'\n9223372036854775807,'x'")]
    [DataRow("CREATE VIEW vz AS SELECT t.OID, \"rowid\", rowid AS q, +rowid FROM t; SELECT * FROM vz LIMIT 1", "'rowid','rowid:1','q','+rowid'\n-5,-5,-5,-5")]
    [DataRow("WITH c AS (SELECT rowid, v FROM k) SELECT * FROM c", "'rowid','v'\n-1,'neg'\n2,'two'\n7,'seven'")]
    public void Execute_RowIdFromInside_IsAnOrdinaryColumn(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT a, (SELECT c FROM u WHERE u.rowid = t.rowid) FROM t", "'a','(SELECT c FROM u WHERE u.rowid = t.rowid)'\n'x',NULL\n'y','y'\n'x',NULL")]
    [DataRow("SELECT a, (SELECT rowid) FROM t", "'a','(SELECT rowid)'\n'x',-5\n'y',3\n'x',9223372036854775807")]
    [DataRow("SELECT a, (VALUES(rowid)) FROM t", "'a','(VALUES(rowid))'\n'x',-5\n'y',3\n'x',9223372036854775807")]
    [DataRow("SELECT a, (SELECT max(column1) FROM (VALUES(1),(rowid))) FROM t", "'a','(SELECT max(column1) FROM (VALUES(1),(rowid)))'\n'x',1\n'y',3\n'x',9223372036854775807")]
    [DataRow("SELECT a, (SELECT rowid FROM u LIMIT 1) FROM t", "'a','(SELECT rowid FROM u LIMIT 1)'\n'x',3\n'y',3\n'x',3")]
    [DataRow("SELECT a, (SELECT rowid FROM (SELECT 5 AS q)) FROM t", "'a','(SELECT rowid FROM (SELECT 5 AS q))'\n'x',-5\n'y',3\n'x',9223372036854775807")]
    [DataRow("SELECT a, (SELECT rowid FROM vagg LIMIT 1) FROM t", "'a','(SELECT rowid FROM vagg LIMIT 1)'\n'x',-5\n'y',3\n'x',9223372036854775807")]
    [DataRow("SELECT (SELECT z FROM (SELECT t.rowid AS z)) FROM t", "'(SELECT z FROM (SELECT t.rowid AS z))'\n-5\n3\n9223372036854775807")]
    [DataRow("SELECT (WITH c AS (SELECT t.rowid AS z) SELECT z FROM c) FROM t", "'(WITH c AS (SELECT t.rowid AS z) SELECT z FROM c)'\n-5\n3\n9223372036854775807")]
    [DataRow("SELECT (SELECT 1 UNION ALL SELECT t.oid ORDER BY 1 DESC LIMIT 1) FROM t", "'(SELECT 1 UNION ALL SELECT t.oid ORDER BY 1 DESC LIMIT 1)'\n1\n3\n9223372036854775807")]
    [DataRow("SELECT (SELECT count(*) FROM u JOIN k ON u.rowid = t.rowid) FROM t", "'(SELECT count(*) FROM u JOIN k ON u.rowid = t.rowid)'\n0\n3\n0")]
    [DataRow("SELECT a FROM t WHERE EXISTS (SELECT 1 FROM u WHERE u.oid = t.oid)", "'a'\n'y'")]
    [DataRow("SELECT a FROM t WHERE 3 IN (SELECT t.rowid)", "'a'\n'y'")]
    [DataRow("SELECT a FROM t ORDER BY (SELECT -t.rowid)", "'a'\n'x'\n'y'\n'x'")]
    [DataRow("SELECT (SELECT rowid FROM u LIMIT 1) FROM r", "'(SELECT rowid FROM u LIMIT 1)'\n3\n3")]
    public void Execute_Subquery_ReadsTheOuterRowId(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT a, count(rowid), sum(rowid), min(rowid), max(oid) FROM t GROUP BY a", "'a','count(rowid)','sum(rowid)','min(rowid)','max(oid)'\n'x',2,9223372036854775802,-5,9223372036854775807\n'y',1,3,3,3")]
    [DataRow("SELECT a, rowid FROM t GROUP BY a", "'a','rowid'\n'x',-5\n'y',3")]
    [DataRow("SELECT a, rowid, max(b) FROM t GROUP BY a", "'a','rowid','max(b)'\n'x',9223372036854775807,3\n'y',3,2")]
    [DataRow("SELECT rowid, count(*) FROM k GROUP BY 1", "'Id','count(*)'\n-1,1\n2,1\n7,1")]
    [DataRow("SELECT count(*) FROM t GROUP BY rowid > 0", "'count(*)'\n1\n2")]
    [DataRow("SELECT a FROM t GROUP BY a HAVING min(rowid) < 0", "'a'\n'x'")]
    [DataRow("SELECT DISTINCT rowid FROM t", "'rowid'\n-5\n3\n9223372036854775807")]
    [DataRow("SELECT count(DISTINCT rowid) FROM t", "'count(DISTINCT rowid)'\n3")]
    [DataRow("SELECT group_concat(a ORDER BY rowid DESC) FROM t", "'group_concat(a ORDER BY rowid DESC)'\n'x,y,x'")]
    [DataRow("SELECT count(*) FILTER (WHERE rowid>0) FROM t", "'count(*) FILTER (WHERE rowid>0)'\n2")]
    public void Execute_Grouping_ReadsTheRowId(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT rowid FROM t UNION ALL SELECT oid FROM k ORDER BY _rowid_", "'rowid'\n-5\n-1\n2\n3\n7\n9223372036854775807")]
    [DataRow("SELECT oid FROM k UNION ALL SELECT rowid FROM t ORDER BY id", "'Id'\n-5\n-1\n2\n3\n7\n9223372036854775807")]
    [DataRow("SELECT id FROM k UNION ALL SELECT rowid FROM t ORDER BY rowid", "'Id'\n-5\n-1\n2\n3\n7\n9223372036854775807")]
    [DataRow("SELECT * FROM k UNION SELECT 1, 1 ORDER BY k.oid DESC", "'Id','v'\n7,'seven'\n2,'two'\n1,1\n-1,'neg'")]
    [DataRow("CREATE TABLE d(z, id INTEGER PRIMARY KEY); INSERT INTO d VALUES(5,1),(4,2); SELECT * FROM d UNION SELECT 9, 0 ORDER BY rowid DESC", "'z','id'\n4,2\n5,1\n9,0")]
    [DataRow("SELECT rowid AS q FROM t UNION SELECT 1 ORDER BY oid COLLATE nocase DESC", "'q'\n9223372036854775807\n3\n1\n-5")]
    [DataRow("SELECT t.oid FROM t, u UNION SELECT 1 ORDER BY t.rowid DESC", "'rowid'\n9223372036854775807\n3\n1\n-5")]
    [DataRow("SELECT \"rowid\" UNION SELECT 1 ORDER BY \"rowid\"", "'\"rowid\"'\n1\n'rowid'")]
    [DataRow("SELECT rowid FROM t EXCEPT SELECT rowid FROM u", "'rowid'\n-5\n9223372036854775807")]
    public void Execute_CompoundOrderBy_FindsTheRowIdByAnyName(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT rowid FROM t, u", "ambiguous column name: rowid")]
    [DataRow("SELECT \"rowid\" FROM t, u", "ambiguous column name: rowid")]
    [DataRow("SELECT x.rowid FROM t x, u x", "ambiguous column name: x.rowid")]
    [DataRow("SELECT oid FROM t, r", "ambiguous column name: oid")]
    [DataRow("SELECT rowid FROM t NATURAL JOIN e", "ambiguous column name: rowid")]
    [DataRow("SELECT * FROM k JOIN k k2 USING(Id) WHERE rowid=2", "ambiguous column name: rowid")]
    [DataRow("SELECT t.rowid FROM t AS x", "no such column: t.rowid")]
    [DataRow("SELECT temp.t.rowid FROM t", "no such column: temp.t.rowid")]
    [DataRow("SELECT rowid FROM (SELECT a FROM t)", "no such column: rowid")]
    [DataRow("SELECT s.rowid FROM (SELECT a FROM t) s", "no such column: s.rowid")]
    [DataRow("SELECT id FROM (SELECT rowid FROM k)", "no such column: id")]
    [DataRow("SELECT oid FROM (SELECT oid AS rowid FROM k)", "no such column: oid")]
    [DataRow("SELECT rowid FROM (VALUES(1))", "no such column: rowid")]
    [DataRow("SELECT rowid", "no such column: rowid")]
    [DataRow("SELECT rowid FROM vw", "no such column: rowid")]
    [DataRow("SELECT rowid FROM vk", "no such column: rowid")]
    [DataRow("WITH c AS (SELECT a FROM t) SELECT rowid FROM c", "no such column: rowid")]
    [DataRow("SELECT rowid FROM (t JOIN u)", "ambiguous column name: rowid")]
    [DataRow("SELECT x.rowid FROM (t JOIN u) x", "no such column: x.rowid")]
    [DataRow("SELECT * FROM t JOIN u USING(rowid)", "cannot join using column rowid - column not present in both tables")]
    [DataRow("SELECT * FROM t JOIN r USING(rowid)", "cannot join using column rowid - column not present in both tables")]
    [DataRow("SELECT t.rowid FROM t LIMIT rowid", "no such column: rowid")]
    [DataRow("SELECT * FROM t UNION SELECT 1, 1 ORDER BY oid", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT * FROM k UNION SELECT 1, 1 ORDER BY oid+1", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT t.oid FROM t, u UNION SELECT 1 ORDER BY rowid", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT \"rowid\" UNION SELECT 1 ORDER BY rowid", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT \"oid\" UNION SELECT 1 ORDER BY \"rowid\"", "1st ORDER BY term does not match any column in the result set")]
    public void Execute_RowIdOutOfReach_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    private static string ErrorOf(string sql) => Assert.ThrowsExactly<SqlException>(() => Show(sql)).Message;

    /// <summary>What the last statement of the script, a SELECT, returns after the others ran over the tables.</summary>
    private static string Show(string sql)
    {
        SqlStatementExecutor database = StatementScripts.NewDatabaseWithEveryStage();
        SqlList<SqlStatement> statements = StatementScripts.Parse(Tables + sql);
        foreach (SqlStatement statement in statements.SkipLast(1))
        {
            database.Execute(statement);
        }

        return SelectQueries.Describe(database.Select.Execute((SqlSelectStatement)statements[^1]));
    }
}
