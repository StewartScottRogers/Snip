using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvgrep.UnitTests;

/// <summary>Runs csvgrep over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvgrepRunner
{
    /// <summary>The fixture: four people, one with an empty city.</summary>
    internal const string PeopleCsv = "name,city,age\nAlice,Paris,30\nBob,London,25\nCarol,Paris,41\nDan,,25\n";

    internal static (int ExitCode, string Output, string Error) Run(
        string[] arguments,
        string standardInput = "",
        Dictionary<string, byte[]>? files = null,
        bool standardInputIsTerminal = false,
        Func<string, Stream>? openFile = null)
    {
        Dictionary<string, byte[]> fileSystem = files ?? [];
        fileSystem.TryAdd("people.csv", Encoding.UTF8.GetBytes(PeopleCsv));
        CsvkitToolEnvironment environment = new(
            _ => null,
            standardInputIsTerminal,
            false,
            0,
            openFile ?? (path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path)));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvgrepTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }
}
