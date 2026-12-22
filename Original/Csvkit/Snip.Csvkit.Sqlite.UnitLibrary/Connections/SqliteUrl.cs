using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>What a sqlite URL connects to: SQLAlchemy 2.1.10's <c>dialects/sqlite/pysqlite.py</c> <c>create_connect_args</c>.</summary>
internal static class SqliteUrl
{
    private const string Memory = ":memory:";

    // The names sqlite3.connect takes. SQLAlchemy ignores every other one unless uri is true, and warns of it.
    private static readonly Dictionary<string, Action<string>> ChecksByName = new()
    {
        ["uri"] = RequireNoSqliteUri,
        ["timeout"] = PythonConversions.RequireFloat,
        ["isolation_level"] = RequireTransactionKind,
        ["detect_types"] = RequireNoTypeDetection,
        ["check_same_thread"] = value => PythonConversions.ToBoolean(value),
        ["cached_statements"] = value => PythonConversions.ToInteger(value),
    };

    /// <summary>The path of the database file, as the URL writes it, or null for a database in memory.</summary>
    /// <exception cref="PythonException">
    /// SQLAlchemy's error for a URL with a user, password, host or port, or for a query value of the wrong kind;
    /// CPython's for a path with a NUL; or <c>NotImplementedError</c>, Snip's own, for <c>uri</c> and <c>detect_types</c>.
    /// </exception>
    internal static string? FindPath(DatabaseUrl url)
    {
        if (HasServer(url))
        {
            throw new PythonException(
                "ArgumentError",
                $"Invalid SQLite URL: {url}\nValid SQLite URL forms are:\n sqlite:///:memory: (or, sqlite://)\n"
                + " sqlite:///relative/path/to/file.db\n sqlite:////absolute/path/to/file.db");
        }

        foreach ((string name, Action<string> check) in ChecksByName)
        {
            url.Query.GetValueOrDefault(name, []).ToList().ForEach(check);
        }

        if (string.IsNullOrEmpty(url.Database) || url.Database == Memory)
        {
            return null;
        }

        // CPython v3.14.0 Objects/unicodeobject.c, PyUnicode_FSConverter.
        return url.Database.Contains('\0') ? throw new PythonException("ValueError", "embedded null byte") : url.Database;
    }

    /// <summary>
    /// Whether SQLAlchemy keeps the connection in a <c>QueuePool</c>, not a <c>SingletonThreadPool</c> (<c>_is_url_file_db</c>).
    /// <c>mode=memory</c> chooses the pool even where it does not choose the database.
    /// </summary>
    internal static bool UsesQueuePool(DatabaseUrl url) =>
        FindPath(url) is not null && !url.Query.GetValueOrDefault("mode", []).SequenceEqual(["memory"]);

    // As Python's truth: an empty text and port 0 are none.
    private static bool HasServer(DatabaseUrl url) =>
        new[] { url.UserName, url.Password, url.Host }.Any(part => !string.IsNullOrEmpty(part)) || url.Port is { IsZero: false };

    private static void RequireNoSqliteUri(string value)
    {
        if (PythonConversions.ToBoolean(value))
        {
            throw new PythonException("NotImplementedError", "Snip does not support uri=true in a sqlite URL");
        }
    }

    // sqlite3's converters for dates and times would change what a query gives.
    private static void RequireNoTypeDetection(string value)
    {
        if (!PythonConversions.ToInteger(value).IsZero)
        {
            throw new PythonException("NotImplementedError", "Snip does not support detect_types in a sqlite URL");
        }
    }

    // CPython v3.14.0 Modules/_sqlite/connection.c. The kinds of BEGIN are alike with one connection.
    private static void RequireTransactionKind(string value)
    {
        if (value.ToUpperInvariant() is not ("DEFERRED" or "IMMEDIATE" or "EXCLUSIVE"))
        {
            throw new PythonException("ValueError", "isolation_level string must be '', 'DEFERRED', 'IMMEDIATE', or 'EXCLUSIVE'");
        }
    }
}
