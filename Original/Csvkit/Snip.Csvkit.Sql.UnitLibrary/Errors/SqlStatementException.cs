namespace Snip.Csvkit.Sql.Errors;

/// <summary>
/// An error from running a statement as SQLAlchemy 2.1.10 raises it (<c>sqlalchemy/exc.py</c>, <c>StatementError</c> and
/// <c>DBAPIError</c>): the driver's class and text, then the statement, its parameters and a link, each on a line of its
/// own. The original error is the <see cref="Exception.InnerException"/>.
/// </summary>
public sealed class SqlStatementException : Exception
{
    // exc.py lines 41-64: the link's version is the first two parts of SQLAlchemy's (__init__.py line 296).
    private const string LinkStart = "https://sqlalche.me/e/21/";

    // The `code` of each DBAPIError subclass, exc.py.
    private static readonly Dictionary<PythonSqliteErrorClass, string> CodesByClass = new()
    {
        [PythonSqliteErrorClass.OperationalError] = "e3q8",
        [PythonSqliteErrorClass.IntegrityError] = "gkpj",
        [PythonSqliteErrorClass.ProgrammingError] = "f405",
        [PythonSqliteErrorClass.DataError] = "9h9h",
        [PythonSqliteErrorClass.DatabaseError] = "4xp6",
    };

    private SqlStatementException(string typeName, string message, Exception innerException)
        : base(message, innerException)
    {
        TypeName = typeName;
    }

    /// <summary>The name of SQLAlchemy's class, such as <c>IntegrityError</c>, which csvkit's handler prints first.</summary>
    public string TypeName { get; }

    /// <summary>
    /// The error for one the driver raised (<c>DBAPIError.instance</c>): SQLAlchemy's class of the same name, whose text ends
    /// with a link.
    /// </summary>
    /// <param name="error">The error, with the class Python's <c>sqlite3</c> raises.</param>
    /// <param name="statement">The statement's text, as given to the driver.</param>
    /// <param name="parameters">The values given to the driver.</param>
    /// <returns>The error to throw.</returns>
    public static SqlStatementException FromDriver(SqlException error, string statement, SqlStatementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(error);
        string typeName = error.PythonClass.ToString();
        string link = $"(Background on this error at: {LinkStart}{CodesByClass[error.PythonClass]})";
        return new SqlStatementException(typeName, TextOf($"(sqlite3.{typeName}) {error.Message}", statement, parameters, link), error);
    }

    /// <summary>
    /// The error for a Python exception raised while an execution's values were converted for the driver: a
    /// <c>StatementError</c>, which has no link (<c>DBAPIError.instance</c>, an <c>orig</c> that is no DBAPI error).
    /// </summary>
    /// <param name="error">The exception.</param>
    /// <param name="pythonTypeName">Its Python type, a built-in such as <c>OverflowError</c>.</param>
    /// <param name="statement">The statement's text.</param>
    /// <param name="parameters">The values as they were before conversion.</param>
    /// <returns>The error to throw.</returns>
    public static SqlStatementException FromConversion(Exception error, string pythonTypeName, string statement, SqlStatementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new SqlStatementException("StatementError", TextOf($"(builtins.{pythonTypeName}) {error.Message}", statement, parameters, null), error);
    }

    /// <summary>Ports <c>StatementError._sql_message</c>: the lines, those that do not apply left out; the parameters show only beside a statement.</summary>
    private static string TextOf(string message, string statement, SqlStatementParameters parameters, string? link)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (string.IsNullOrEmpty(statement))
        {
            return string.Join('\n', new[] { message, link }.OfType<string>());
        }

        string? parametersLine = parameters.Text is null ? null : $"[parameters: {parameters.Text}]";
        return string.Join('\n', new[] { message, $"[SQL: {statement}]", parametersLine, link }.OfType<string>());
    }
}
