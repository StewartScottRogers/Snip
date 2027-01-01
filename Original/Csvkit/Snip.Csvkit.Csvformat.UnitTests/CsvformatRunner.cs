using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvformat.UnitTests;

/// <summary>Runs csvformat over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvformatRunner
{
    /// <summary>A small fixture: a header and two rows, one field holding the delimiter and one a quote.</summary>
    internal const string Fixture = "a,b,c\n1,\"x,y\",3\n4,\"say \"\"hi\"\"\",6\n";

    /// <summary>Zero bytes inside, alone as and at the end of a value.</summary>
    internal const string ZeroBytesCsv = "a,b\nx\0y,2\n\0,z\0\n";

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false)
    {
        Dictionary<string, byte[]> fileSystem = new()
        {
            ["data.csv"] = Encoding.UTF8.GetBytes(Fixture),
            ["zero-bytes.csv"] = Encoding.UTF8.GetBytes(ZeroBytesCsv),
        };
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvformatTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }
}
