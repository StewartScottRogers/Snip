using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Errors;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// The database errors of csvsql and sql2csv as the exceptions csvkit's handler reports: with <c>-v</c> it shows the class
/// by its full name, <c>sqlalchemy.exc.OperationalError</c>, and without it by its last part.
/// </summary>
public static class DatabaseErrors
{
    /// <summary>A statement's error as SQLAlchemy raises it.</summary>
    /// <param name="error">The error, with SQLAlchemy's class name and text.</param>
    /// <returns>The exception to throw.</returns>
    public static PythonException OfStatement(SqlStatementException error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new PythonException("sqlalchemy.exc." + error.TypeName, error.Message);
    }

    /// <summary>
    /// The error of a file <see cref="DatabaseConnection.Open"/> cannot read, which SQLite finds only when the first
    /// statement runs.
    /// </summary>
    /// <param name="error">What <see cref="DatabaseConnection.Open"/> threw.</param>
    /// <param name="firstStatement">The first statement's text, or an empty string to name none.</param>
    /// <returns>The exception to throw.</returns>
    public static PythonException OfUnreadableDatabase(SqlException error, string firstStatement) =>
        OfStatement(SqlStatementException.FromDriver(error, firstStatement, SqlStatementParameters.None));

    /// <summary>The error of a database that <see cref="DatabaseConnection.Close"/> cannot save: Snip's own, as SQLite writes the file earlier.</summary>
    /// <param name="error">What <see cref="DatabaseConnection.Close"/> threw.</param>
    /// <returns>The exception to throw.</returns>
    public static PythonException OfClose(SqlException error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new PythonException("sqlalchemy.exc." + error.PythonClass, error.Message);
    }
}
