using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// The dialects and drivers SQLAlchemy 2.1.10 has (each <c>dialects/*/__init__.py</c>), as csvkit finds them with only its
/// own requirements installed: sqlite's driver comes with Python, and every other one is a package that is not there.
/// </summary>
internal static class DatabaseDialects
{
    /// <summary>csvkit 2.2.0's text for a driver that cannot be imported (<c>sql2csv.py</c> lines 60-68, <c>csvsql.py</c> lines 150-158).</summary>
    internal const string MissingDriver =
        "You don't appear to have the necessary database backend installed for connection string you're "
        + "trying to use. Available backends include:\n\nPostgreSQL:\tpip install psycopg2\nMySQL:\t\tpip "
        + "install mysql-connector-python OR pip install mysqlclient\n\nFor details on connection strings "
        + "and other backends, please see the SQLAlchemy documentation on dialects at:\n\n"
        + "https://www.sqlalchemy.org/docs/dialects/";

    private const string DefaultDriver = "base";

    private static readonly string[] MySqlDrivers =
        [DefaultDriver, "aiomysql", "asyncmy", "cymysql", "mariadbconnector", "mysqlconnector", "mysqldb", "pymysql", "pyodbc"];

    private static readonly Dictionary<string, string[]> DriversByDialect = new()
    {
        ["mariadb"] = MySqlDrivers,
        ["mssql"] = [DefaultDriver, "aioodbc", "mssqlpython", "pymssql", "pyodbc"],
        ["mysql"] = MySqlDrivers,
        ["oracle"] = [DefaultDriver, "cx_oracle", "oracledb", "oracledb_async"],
        ["postgresql"] = [DefaultDriver, "asyncpg", "pg8000", "psycopg", "psycopg2", "psycopg2cffi", "psycopg_async"],
        ["sqlite"] = [DefaultDriver, "aiosqlite", "pysqlcipher", "pysqlite"],
    };

    private static readonly string[] PythonsOwn = ["sqlite", "sqlite+base", "sqlite+pysqlite"];

    /// <summary>Returns when a URL's driver name is Python's own sqlite3.</summary>
    /// <exception cref="PythonException">
    /// csvkit's <c>ImportError</c> for a driver SQLAlchemy knows, or SQLAlchemy's <c>NoSuchModuleError</c>.
    /// </exception>
    internal static void RequireSqlite(string driverName)
    {
        string[] parts = driverName.Split('+', 2);
        string driver = parts.Length == 2 ? parts[1] : DefaultDriver;
        if (!DriversByDialect.GetValueOrDefault(parts[0], []).Contains(driver))
        {
            throw new PythonException("NoSuchModuleError", $"Can't load plugin: sqlalchemy.dialects:{driverName.Replace('+', '.')}");
        }

        if (!PythonsOwn.Contains(driverName))
        {
            throw new PythonException("ImportError", MissingDriver);
        }
    }
}
