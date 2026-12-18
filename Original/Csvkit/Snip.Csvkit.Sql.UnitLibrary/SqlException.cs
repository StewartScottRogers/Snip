namespace Snip.Csvkit.Sql;

/// <summary>
/// An error SQLite would report for a statement, carrying SQLite's own message text, such as
/// <c>unrecognized token: "@"</c>. Python's <c>sqlite3</c> raises the same text as an <c>OperationalError</c>.
/// </summary>
public sealed class SqlException : Exception
{
    /// <summary>Creates the exception with SQLite's message text.</summary>
    /// <param name="message">The message exactly as SQLite words it.</param>
    public SqlException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with no message; prefer the constructor that takes SQLite's text.</summary>
    public SqlException()
    {
    }

    /// <summary>Creates the exception with SQLite's message text and the exception that caused it.</summary>
    /// <param name="message">The message exactly as SQLite words it.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public SqlException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
