using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Compound;
using Snip.Csvkit.Sql.Execution.Grouping;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Parsing.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Runs a script of statements as the sqlite3 3.50.4 shell runs one statement per line in <c>.mode quote</c>, so the
/// transcript reads as the shell's: each SELECT's and RETURNING clause's rows (values joined by commas, no header), and for a failing statement
/// <c>error: message</c> before the script goes on. The expected transcripts were observed from that shell.
/// </summary>
internal static class StatementScripts
{
    internal static DateTimeOffset StatementTime { get; } = new(2026, 12, 18, 7, 9, 5, TimeSpan.Zero);

    internal static SqlStatementExecutor NewDatabase() =>
        new(new SqlCatalogue(), new SqlSelectEnvironment(new FakeNoTables(), SqlFunctionRegistry.BuiltIn, StatementTime));

    /// <summary>A new database whose SELECTs may also group, compound and use WITH, as a session's do.</summary>
    /// <param name="parameters">The bound parameters, or null for none.</param>
    internal static SqlStatementExecutor NewDatabaseWithEveryStage(IReadOnlyDictionary<string, SqlValue>? parameters = null) =>
        new(new SqlCatalogue(), new SqlSelectEnvironment(new FakeNoTables(), SqlFunctionRegistry.BuiltIn, StatementTime)
        {
            Grouping = new SqlGroupingStage(),
            Compounds = new SqlCompoundRunner(),
            CommonTables = new SqlCommonTableBinder(),
            Parameters = parameters ?? new Dictionary<string, SqlValue>(),
        });

    /// <summary>Runs the script on a new database and returns its transcript.</summary>
    internal static string Run(string sql) => Run(NewDatabase(), sql);

    /// <summary>Runs the script on the database and returns its transcript.</summary>
    internal static string Run(SqlStatementExecutor database, string sql)
    {
        List<string> lines = [];
        foreach (SqlStatement statement in Parse(sql))
        {
            try
            {
                lines.AddRange(RunOne(database, statement));
            }
            catch (SqlException error)
            {
                lines.Add("error: " + error.Message);
            }
        }

        return string.Join("\n", lines);
    }

    /// <summary>The changes count each statement of the script returns, space separated.</summary>
    internal static string Changes(string sql)
    {
        SqlStatementExecutor database = NewDatabase();
        return string.Join(' ', Parse(sql).Select(statement => database.Execute(statement).RowsWritten));
    }

    /// <summary>The error the script raises: its last statement, after the others ran, or the parser.</summary>
    internal static string ErrorOf(string sql) => ErrorOf(NewDatabase(), sql);

    /// <summary>The error the script raises on the database: its last statement, after the others ran, or the parser.</summary>
    internal static string ErrorOf(SqlStatementExecutor database, string sql)
    {
        return Assert.ThrowsExactly<SqlException>(() =>
        {
            SqlList<SqlStatement> statements = Parse(sql);
            foreach (SqlStatement statement in statements)
            {
                RunOne(database, statement).ToList();
            }
        }).Message;
    }

    /// <summary>The table's rows as <c>SELECT rowid, * FROM table</c> shows them, one line each.</summary>
    internal static string Dump(SqlStatementExecutor database, string table)
    {
        SqlTable found = database.Catalogue.FindTable(new SqlQualifiedName(null, table))!;
        return string.Join("\n", found.RowIds.Select(rowId => string.Join(',', [rowId.ToString(System.Globalization.CultureInfo.InvariantCulture), .. found.FindRow(rowId)!.Select(Quoted)])));
    }

    /// <summary>Runs the script on a new database and returns the table's rows as <see cref="Dump"/> shows them.</summary>
    internal static string RunAndDump(string sql, string table)
    {
        SqlStatementExecutor database = NewDatabase();
        string transcript = Run(database, sql);
        return transcript.Length == 0 ? Dump(database, table) : transcript + "\n" + Dump(database, table);
    }

    internal static SqlList<SqlStatement> Parse(string sql) => SqlStatementParser.Parse(sql, new SqlSelectParser());

    private static IEnumerable<string> RunOne(SqlStatementExecutor database, SqlStatement statement)
    {
        if (statement is SqlSelectStatement select)
        {
            return Lines(database.Select.Execute(select));
        }

        return database.Execute(statement).Returned is SqlSelectResult returned ? Lines(returned) : [];
    }

    private static IEnumerable<string> Lines(SqlSelectResult result) => result.Rows.Select(row => string.Join(',', row.Select(Quoted)));

    private static string Quoted(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => "NULL",
        SqlStorageClass.Text => "'" + value.Text.Replace("'", "''", StringComparison.Ordinal) + "'",
        SqlStorageClass.Blob => "X'" + Convert.ToHexString(value.Blob.Span) + "'",
        _ => SqlAffinityConversion.ToText(value).Text,
    };

    /// <summary>The tables the executor replaces with its catalogue.</summary>
    private sealed class FakeNoTables : ITableSource
    {
        public bool TryFindTable(SqlQualifiedName name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out SqlTableContents? table)
        {
            table = null;
            return false;
        }
    }
}
