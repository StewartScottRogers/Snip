using Snip.Csvkit.Sql.Execution.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Finding rows by key gives what a scan gives, over random small tables and conditions. A condition is run as it is, and after a
/// function call that is true, which makes every row be read. Each seed is a case of its own, so that a failure can be run again.
/// </summary>
[TestClass]
public sealed class SqlKeyLookupAgainstScanTests
{
    private const int CasesPerSeed = 20;

    private static readonly string[] Types = ["", "INTEGER", "REAL", "NUMERIC", "TEXT", "BLOB", "TEXT COLLATE NOCASE", "TEXT COLLATE NOCASE", "COLLATE NOCASE", "COLLATE RTRIM", "TEXT COLLATE RTRIM"];

    private static readonly string[] Values =
    [
        "0", "1", "2", "3", "-1", "1.0", "2.5", "'1'", "'2'", "'1.0'", "' 1'", "'a'", "'A'", "'a '", "'b'", "''", "'B'", "'b '", "x'31'", "x'61'", "NULL",
        "9007199254740993", "9007199254740992.0", "9223372036854775807", "9223372036854775807.0", "-9223372036854775808", "-9223372036854775808.0",
    ];

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void Where_OfRandomConditions_GivesWhatAScanGives(int seed)
    {
        Random random = new(seed);
        int narrowed = 0;
        for (int number = 0; number < CasesPerSeed; number++)
        {
            // Few values, so that many conditions find a row: always texts that a collation makes equal, NULL, and what abs() fails for.
            string[] values = ["'a'", "'A'", "NULL", "-9223372036854775808", .. Enumerable.Range(0, 4).Select(_ => Pick(random, Values))];
            string schema = Schema(random, values);
            string condition = Condition(random, values);
            foreach (string statement in Statements(random))
            {
                (string found, int readByKey) = Run(schema, statement, ":one AND " + condition);
                (string scanned, int read) = Run(schema, statement, "abs(:one) AND " + condition);

                Assert.AreEqual(scanned, found, $"case {number}: {schema}\n{statement} WHERE {condition}");
                narrowed += readByKey < read ? 1 : 0;
            }
        }

        Assert.IsGreaterThan(CasesPerSeed / 4, narrowed, "too few conditions were looked up by key for the comparison to say much");
    }

    private static (string Transcript, int ParameterReads) Run(string schema, string statement, string where)
    {
        CountingParameters parameters = new();
        SqlStatementExecutor database = StatementScripts.NewDatabaseWithEveryStage(parameters);
        StatementScripts.Run(database, schema);
        // A trigger can use no parameter, and reads the row that fired it as NEW.
        string condition = statement.StartsWith("CREATE", StringComparison.Ordinal)
            ? where.Replace(":one", "1", StringComparison.Ordinal).Replace("o.x", "new.x", StringComparison.Ordinal)
            : where;
        string transcript = StatementScripts.Run(database, statement.Replace("WHERE ?", "WHERE " + condition, StringComparison.Ordinal));
        return (transcript + "\n" + StatementScripts.Run(database, "SELECT * FROM t; SELECT * FROM o;"), parameters.Reads);
    }

    private static string Schema(Random random, string[] values)
    {
        string[] keys =
        [
            "a INTEGER PRIMARY KEY, b {0}, c {1}, UNIQUE(b)", "a {0} PRIMARY KEY, b {1}, c {2} UNIQUE", "a {0}, b {1}, c {2}, UNIQUE(a, b)",
            "a {0}, b {1}, c {2}, PRIMARY KEY(b, a DESC)) WITHOUT ROWID", "a {0}, b {1} UNIQUE, c AS (abs(b)) UNIQUE", "a {0} UNIQUE, b {1}, c AS (b) STORED UNIQUE",
        ];
        string columns = string.Format(System.Globalization.CultureInfo.InvariantCulture, Pick(random, keys), Pick(random, Types), Pick(random, Types), Pick(random, Types));
        string table = columns.EndsWith("ROWID", StringComparison.Ordinal) ? $"CREATE TABLE t({columns};" : $"CREATE TABLE t({columns});";
        string[] indexes = ["", "CREATE UNIQUE INDEX i ON t(b COLLATE NOCASE);", "CREATE UNIQUE INDEX i ON t(b COLLATE BINARY);", "CREATE UNIQUE INDEX i ON t(b COLLATE BINARY);", "CREATE UNIQUE INDEX i ON t(c) WHERE b > 1;", "CREATE UNIQUE INDEX i ON t(b, c);", "CREATE UNIQUE INDEX i ON t(b || 'x');"];
        string rows = string.Concat(Enumerable.Range(0, 9).Select(_ => columns.Contains(" AS ", StringComparison.Ordinal)
            ? $"INSERT OR IGNORE INTO t(a, b) VALUES({Pick(random, values)}, {Pick(random, values)});"
            : $"INSERT OR IGNORE INTO t(a, b, c) VALUES({Pick(random, values)}, {Pick(random, values)}, {Pick(random, values)});"));
        return $"{table} {Pick(random, indexes)} {rows} CREATE TABLE o(x {Pick(random, Types)}, y {Pick(random, Types)});"
            + $"INSERT INTO o VALUES({Pick(random, values)}, {Pick(random, values)}), ({Pick(random, values)}, {Pick(random, values)});";
    }

    private static string[] Statements(Random random) =>
    [
        "SELECT *, typeof(a) FROM t WHERE ?;",
        "SELECT x, y, (SELECT count(*) || '/' || max(quote(b)) FROM t WHERE ?) FROM o;",
        $"UPDATE OR {Pick(random, ["REPLACE", "IGNORE", "ABORT", "FAIL"])} t SET b = {Pick(random, ["a", "3", "b", "(SELECT count(*) FROM t) + b"])} WHERE ?;",
        "DELETE FROM t WHERE ?;",
        "CREATE TRIGGER r AFTER INSERT ON o BEGIN UPDATE OR IGNORE t SET b = 7 WHERE ?; DELETE FROM t WHERE ? AND a = new.y; END; INSERT INTO o SELECT b, a FROM t;",
    ];

    private static string Condition(Random random, string[] values)
    {
        string condition = Term(random, values);
        for (int more = random.Next(3); more > 0; more--)
        {
            condition += $" {Pick(random, ["AND", "AND", "AND", "OR"])} {Term(random, values)}";
        }

        return $"({condition})";
    }

    private static string Term(Random random, string[] values)
    {
        if (random.Next(6) == 0)
        {
            return "abs(c) >= 0";
        }

        string column = Pick(random, ["a", "b", "c", "rowid", "a", "b", "c", "t.b", "b", "+b"]);
        string value = Pick(random, [Pick(random, values), Pick(random, values), Pick(random, values), Pick(random, values), $"CAST({Pick(random, values)} AS {Pick(random, ["TEXT", "INTEGER", "BLOB"])})", Pick(random, ["a", "b", "1 + 1", ":one", "o.x", "o.x", "'B' COLLATE NOCASE", "abs(-1)", "(SELECT 1)"])]);
        string comparison = Pick(random, ["=", "=", "=", "=", "=", "=", "=", "=", "IS", "<", "<>"]);
        return random.Next(3) == 0 ? $"{value} {comparison} {column}" : $"{column} {comparison} {value}";
    }

    private static string Pick(Random random, string[] choices) => choices[random.Next(choices.Length)];
}
