using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvclean.UnitTests;

/// <summary>Runs csvclean over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvcleanRunner
{
    /// <summary>csvkit's <c>examples/bad.csv</c>: one long and one short row between good ones.</summary>
    internal const string BadCsv = "column_a,column_b,column_c\n1,27,,I'm too long!\n,I'm too short!\n0,mixed types.... uh oh,17\n";

    /// <summary>csvkit's <c>examples/test_join_short_rows.csv</c>.</summary>
    internal const string JoinShortRowsCsv = "a,b,c\n1,cat\ndog,c\n3,b,c\n";

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", Dictionary<string, byte[]>? files = null, bool standardInputIsTerminal = false)
    {
        Dictionary<string, byte[]> fileSystem = files ?? new Dictionary<string, byte[]> { ["bad.csv"] = Encoding.UTF8.GetBytes(BadCsv) };
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvcleanTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }
}
