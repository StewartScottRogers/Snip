using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sqlite.Connections;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary>Which error each driver name ends in with only csvkit's requirements installed.</summary>
[TestClass]
public sealed class DatabaseDialectsTests
{
    [TestMethod]
    [DataRow("sqlite")]
    [DataRow("sqlite+pysqlite")]
    public void RequireSqlite_PythonsOwnDriver_Returns(string driverName)
    {
        DatabaseDialects.RequireSqlite(driverName);
    }

    /// <summary>csvkit 2.2.0 sql2csv.py lines 60-68 and csvsql.py lines 150-158.</summary>
    [TestMethod]
    [DataRow("postgresql")]
    [DataRow("postgresql+psycopg2")]
    [DataRow("mysql")]
    [DataRow("mariadb+pymysql")]
    [DataRow("mssql")]
    [DataRow("oracle+cx_oracle")]
    [DataRow("sqlite+aiosqlite")]
    public void RequireSqlite_DriverNotInstalled_IsCsvkitsImportError(string driverName)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => DatabaseDialects.RequireSqlite(driverName));

        Assert.AreEqual("ImportError", error.TypeName);
        Assert.AreEqual(
            "You don't appear to have the necessary database backend installed for connection string you're trying to use. "
            + "Available backends include:\n\nPostgreSQL:\tpip install psycopg2\nMySQL:\t\tpip install mysql-connector-python "
            + "OR pip install mysqlclient\n\nFor details on connection strings and other backends, please see the SQLAlchemy "
            + "documentation on dialects at:\n\nhttps://www.sqlalchemy.org/docs/dialects/",
            error.Message);
    }

    /// <summary>SQLAlchemy 2.1.10 util/langhelpers.py lines 501-503; it is no ImportError, so csvkit adds nothing.</summary>
    [TestMethod]
    [DataRow("postgres", "postgres")]
    [DataRow("SQLite", "SQLite")]
    [DataRow("sqlite+nothing", "sqlite.nothing")]
    public void RequireSqlite_NoSuchDialect_IsSqlalchemysError(string driverName, string plugin)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => DatabaseDialects.RequireSqlite(driverName));

        Assert.AreEqual("NoSuchModuleError", error.TypeName);
        Assert.AreEqual($"Can't load plugin: sqlalchemy.dialects:{plugin}", error.Message);
    }
}
