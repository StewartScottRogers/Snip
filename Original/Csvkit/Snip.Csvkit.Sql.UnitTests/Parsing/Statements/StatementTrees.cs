using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>Parses statements for the tests, with <see cref="StatementClauseParser"/> standing in for the SELECT parser.</summary>
internal static class StatementTrees
{
    /// <summary>The table <c>t</c>, unqualified.</summary>
    internal static readonly SqlQualifiedName TableT = new(null, "t");

    /// <summary>Parses <paramref name="sql"/>, which must hold exactly one statement.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <returns>The statement's tree.</returns>
    internal static SqlStatement ParseOne(string sql)
    {
        SqlList<SqlStatement> statements = SqlStatementParser.Parse(sql, new StatementClauseParser());
        Assert.HasCount(1, statements, sql);
        return statements[0];
    }

    /// <summary>Parses the one CREATE TABLE of <paramref name="sql"/>.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <returns>The statement.</returns>
    internal static SqlCreateTableStatement ParseCreateTable(string sql) => (SqlCreateTableStatement)ParseOne(sql);

    /// <summary>Parses <c>CREATE TABLE t(...)</c> holding <paramref name="column"/> and gives its one column.</summary>
    /// <param name="column">The column definition's text.</param>
    /// <returns>The column.</returns>
    internal static SqlColumnDefinition ParseColumn(string column) => ParseCreateTable($"CREATE TABLE t({column})").Columns.Single();

    /// <summary>The message of the <see cref="SqlException"/> parsing <paramref name="sql"/> throws.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <returns>The message.</returns>
    internal static string StatementErrorOf(string sql) =>
        Assert.ThrowsExactly<SqlException>(() => SqlStatementParser.Parse(sql, new StatementClauseParser())).Message;
}
