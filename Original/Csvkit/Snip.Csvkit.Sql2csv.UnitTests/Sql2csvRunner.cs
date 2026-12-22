using System.Text;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Sqlite.UnitTests.Reading;

namespace Snip.Csvkit.Sql2csv.UnitTests;

/// <summary>Runs sql2csv over files in a temporary directory of its own, and captures its exit code and both outputs.</summary>
internal sealed class Sql2csvRunner : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-sql2csv-");

    /// <summary>A database of one table, t(i, r, s, b), and a view of it, v.</summary>
    internal static byte[] DatabaseWithView { get; } = new SqliteFileBuilder()
        .Table("t", "CREATE TABLE t(i INTEGER, r REAL, s TEXT, b BLOB)", [1L, 1.5, "x,y", new byte[] { 0x00, 0x41, 0xFF }], [null, null, null, null])
        .Schema("view", "v", "v", 0L, "CREATE VIEW v AS SELECT i FROM t")
        .Build();

    /// <summary>The path of a file in the directory.</summary>
    internal string PathOf(string name) => Path.Join(directory.FullName, name);

    /// <summary>The URL of a database file in the directory.</summary>
    internal string UrlOf(string name) => "sqlite:///" + PathOf(name);

    /// <summary>Writes a file.</summary>
    internal string Write(string name, byte[] bytes)
    {
        File.WriteAllBytes(PathOf(name), bytes);
        return PathOf(name);
    }

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false)
    {
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, File.OpenRead);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = Sql2csvTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }

    /// <summary>Runs a query that must succeed, and returns the CSV.</summary>
    internal static string Query(string sql, params string[] arguments)
    {
        (int exitCode, string output, string error) = Run([.. arguments, "--query", sql]);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
        return output;
    }

    internal static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    public void Dispose() => directory.Delete(recursive: true);
}
