using Snip.Csvkit.Sql;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// The errors a database file that cannot be read raises. SQLite's texts are observed from the 3.50.4 shell, and
/// Python raises each as a <c>DatabaseError</c> (CPython v3.14.0 <c>get_exception_class</c>, <c>Modules/_sqlite/util.c</c>).
/// </summary>
internal static class SqliteErrors
{
    /// <summary>SQLite's error for a file that contradicts its own format (<c>SQLITE_CORRUPT</c>).</summary>
    internal static SqlException Malformed() => new("database disk image is malformed", PythonSqliteErrorClass.DatabaseError);

    /// <summary>SQLite's error for a file whose header is not a database's (<c>SQLITE_NOTADB</c>).</summary>
    internal static SqlException NotADatabase() => new("file is not a database", PythonSqliteErrorClass.DatabaseError);

    /// <summary>SQLite's error for a <c>sqlite_schema</c> row it cannot use.</summary>
    internal static SqlException MalformedSchema(string name, string detail = "") =>
        new($"malformed database schema ({name}){detail}", PythonSqliteErrorClass.DatabaseError);
}
