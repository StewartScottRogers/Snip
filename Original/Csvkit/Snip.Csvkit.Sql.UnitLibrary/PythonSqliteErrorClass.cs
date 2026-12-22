namespace Snip.Csvkit.Sql;

/// <summary>
/// The classes of CPython's <c>sqlite3</c> module that a <see cref="SqlException"/> stands for; each member is named
/// exactly as Python names the class. CPython v3.14.0 chooses one from SQLite's result code
/// (<c>get_exception_class</c>, <c>Modules/_sqlite/util.c</c>).
/// </summary>
public enum PythonSqliteErrorClass
{
    /// <summary>SQLite's general error, <c>SQLITE_ERROR</c>: a syntax error, a missing table, a full database.</summary>
    OperationalError,

    /// <summary>A constraint that failed (<c>SQLITE_CONSTRAINT</c>) or a <c>datatype mismatch</c> (<c>SQLITE_MISMATCH</c>).</summary>
    IntegrityError,

    /// <summary>A mistake <c>sqlite3</c> finds itself: a second statement, or a wrong count of parameter values.</summary>
    ProgrammingError,

    /// <summary>A <c>string or blob too big</c> (<c>SQLITE_TOOBIG</c>).</summary>
    DataError,

    /// <summary>A file that is no database (<c>SQLITE_NOTADB</c>) or a damaged one (<c>SQLITE_CORRUPT</c>).</summary>
    DatabaseError,
}
