namespace Snip.Csvkit.Sql;

/// <summary>
/// An error SQLite would report for a statement, carrying SQLite's own message text, such as
/// <c>unrecognized token: "@"</c>, and the class Python's <c>sqlite3</c> raises it as.
/// </summary>
public sealed class SqlException : Exception
{
    /// <summary>Creates an <see cref="PythonSqliteErrorClass.OperationalError"/> with SQLite's message text.</summary>
    /// <param name="message">The message exactly as SQLite words it.</param>
    public SqlException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with its message text and the class Python raises it as.</summary>
    /// <param name="message">The message exactly as SQLite, or CPython's <c>sqlite3</c>, words it.</param>
    /// <param name="pythonClass">The class Python's <c>sqlite3</c> raises.</param>
    public SqlException(string message, PythonSqliteErrorClass pythonClass)
        : base(message)
    {
        PythonClass = pythonClass;
    }

    /// <summary>Creates the exception with no message; prefer a constructor that takes SQLite's text.</summary>
    public SqlException()
    {
    }

    /// <summary>
    /// Creates an <see cref="PythonSqliteErrorClass.OperationalError"/> with SQLite's message text and the exception that
    /// caused it.
    /// </summary>
    /// <param name="message">The message exactly as SQLite words it.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public SqlException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>The class Python's <c>sqlite3</c> raises this error as.</summary>
    public PythonSqliteErrorClass PythonClass { get; }
}
