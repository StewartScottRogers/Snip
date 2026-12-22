using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Errors;
using Snip.Csvkit.Sql.Session;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>Runs a statement on a session as SQLAlchemy 2.1.10 does, whose errors name the statement and its parameters.</summary>
internal static class AgateSqlDriver
{
    /// <summary>Runs a statement that has no parameters.</summary>
    /// <param name="session">The session.</param>
    /// <param name="sql">The statement.</param>
    /// <exception cref="SqlStatementException">SQLite's error.</exception>
    internal static void Execute(SqlSession session, string sql) =>
        Run(sql, () => SqlStatementParameters.None, () => session.Execute(sql));

    /// <summary>Ports the driver's half of <c>Connection._handle_dbapi_exception</c> (<c>engine/base.py</c>).</summary>
    /// <param name="sql">The statement the error shows.</param>
    /// <param name="parameters">Gives the parameters the error shows; asked only when there is one.</param>
    /// <param name="run">Runs the statement.</param>
    /// <exception cref="SqlStatementException">SQLite's error.</exception>
    internal static void Run(string sql, Func<SqlStatementParameters> parameters, Action run)
    {
        try
        {
            run();
        }
        catch (SqlException error)
        {
            throw SqlStatementException.FromDriver(error, sql, parameters());
        }
    }
}
