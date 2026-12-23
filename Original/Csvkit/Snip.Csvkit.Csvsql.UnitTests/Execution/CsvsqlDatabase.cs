using System.Text;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Csvsql.Execution;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Csvsql.UnitTests.Execution;

/// <summary>Runs csvsql on the real disk, over CSV, SQL and database files in a temporary directory of its own.</summary>
internal sealed class CsvsqlDatabase : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-csvsql-");

    /// <summary>The database file's path.</summary>
    internal string DatabasePath => PathOf("x.db");

    /// <summary>The database file's URL.</summary>
    internal string Url => "sqlite:///" + DatabasePath;

    /// <summary>The database file's bytes.</summary>
    internal byte[] Bytes => File.ReadAllBytes(DatabasePath);

    internal string PathOf(string name) => Path.Join(directory.FullName, name);

    /// <summary>Writes a file as UTF-8; returns its path.</summary>
    internal string Write(string name, string text)
    {
        File.WriteAllText(PathOf(name), text, new UTF8Encoding(false));
        return PathOf(name);
    }

    /// <summary>Runs csvsql.</summary>
    internal static (int ExitCode, string Output, string Error) Run(params string[] arguments) => Run(new DiskSqliteFileStore(), arguments);

    /// <summary>Runs csvsql with the database files in a store.</summary>
    internal static (int ExitCode, string Output, string Error) Run(ISqliteFileStore files, params string[] arguments) => Run(files, File.OpenRead, arguments);

    /// <summary>Runs csvsql with its CSV and query files opened by <paramref name="openFile"/>.</summary>
    internal static (int ExitCode, string Output, string Error) RunOpening(Func<string, Stream> openFile, params string[] arguments) => Run(new DiskSqliteFileStore(), openFile, arguments);

    private static (int ExitCode, string Output, string Error) Run(ISqliteFileStore files, Func<string, Stream> openFile, string[] arguments)
    {
        CsvkitToolEnvironment environment = new(_ => null, false, false, 0, openFile);
        using StringWriter output = new();
        using StringWriter error = new();
        DatabaseConnectionRunner runner = new(CsvsqlRunner.Clock, files);
        int exitCode = CsvsqlTool.Run(arguments, new CsvsqlStreams(TextReader.Null, output, error), environment, runner, CsvsqlRunner.Clock);
        return (exitCode, output.ToString(), error.ToString());
    }

    /// <summary>Runs csvsql on the database file.</summary>
    internal (int ExitCode, string Output, string Error) RunOnFile(params string[] arguments) => Run(["--db", Url, .. arguments]);

    /// <summary>Runs csvsql on the database file, where it must succeed and print nothing.</summary>
    internal void Load(params string[] arguments) => Assert.AreEqual((0, string.Empty, string.Empty), RunOnFile(arguments));

    /// <summary>The rows of a query on the saved file, each with <c>|</c> between its values.</summary>
    internal string[] Rows(string sql) => Rows(new DiskSqliteFileStore(), Url, sql);

    /// <summary>The rows of a query on a saved file of a store.</summary>
    internal static string[] Rows(ISqliteFileStore files, string url, string sql) =>
        [.. DatabaseConnection.Open(url, [], TimeProvider.System, files).Execute(sql).Rows.Select(row => string.Join('|', row.Select(Show)))];

    /// <summary>The names of the saved file's tables.</summary>
    internal string[] Tables() =>
        [.. DatabaseConnection.Open(Url, [], TimeProvider.System, new DiskSqliteFileStore()).Session.Catalogue.MainObjects.Select(entry => entry.Name)];

    /// <summary>The CREATE statements the saved file holds.</summary>
    internal string?[] CreateTexts() =>
        [.. DatabaseConnection.Open(Url, [], TimeProvider.System, new DiskSqliteFileStore()).Session.Catalogue.MainObjects.Select(entry => entry.Sql)];

    public void Dispose() => directory.Delete(recursive: true);

    private static string Show(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => "NULL",
        SqlStorageClass.Integer => FormattableString.Invariant($"{value.Integer}"),
        SqlStorageClass.Real => FormattableString.Invariant($"{value.Real:0.0###}"),
        _ => value.Text,
    };
}
