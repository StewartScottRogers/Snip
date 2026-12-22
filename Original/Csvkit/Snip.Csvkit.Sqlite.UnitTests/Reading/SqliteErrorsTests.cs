using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>
/// CPython v3.14.0 <c>get_exception_class</c> (<c>Modules/_sqlite/util.c</c>) names <c>SQLITE_CORRUPT</c>, and by default
/// <c>SQLITE_NOTADB</c>, <c>DatabaseError</c>.
/// </summary>
[TestClass]
public sealed class SqliteErrorsTests
{
    [TestMethod]
    public void EachError_IsPythonsDatabaseError()
    {
        (SqlException Error, string Message)[] errors =
        [
            (SqliteErrors.Malformed(), "database disk image is malformed"),
            (SqliteErrors.NotADatabase(), "file is not a database"),
            (SqliteErrors.MalformedSchema("t"), "malformed database schema (t)"),
            (SqliteErrors.MalformedSchema("t", " - invalid rootpage"), "malformed database schema (t) - invalid rootpage"),
        ];

        foreach ((SqlException error, string message) in errors)
        {
            Assert.AreEqual(message, error.Message);
            Assert.AreEqual(PythonSqliteErrorClass.DatabaseError, error.PythonClass, message);
        }
    }
}
