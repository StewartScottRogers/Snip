using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvcut.UnitTests;

/// <summary>Runs csvcut over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvcutRunner
{
    /// <summary>csvkit's <c>examples/dummy.csv</c>.</summary>
    internal const string DummyCsv = "a,b,c\n1,2,3\n";

    /// <summary>A small fixture with a short row and a row whose name and age are empty.</summary>
    internal const string PeopleCsv = "id,name,age\n1,ann,30\n2,,\n3,bob\n";

    /// <summary>Zero bytes inside, alone as and at the end of a value.</summary>
    internal const string ZeroBytesCsv = "a,b\nx\0y,2\n\0,z\0\n";

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false)
    {
        Dictionary<string, byte[]> fileSystem = new()
        {
            ["dummy.csv"] = Encoding.UTF8.GetBytes(DummyCsv),
            ["people.csv"] = Encoding.UTF8.GetBytes(PeopleCsv),
            ["latin1.csv"] = [0x61, 0x0A, 0xE9, 0x0A],
            ["zero-bytes.csv"] = Encoding.UTF8.GetBytes(ZeroBytesCsv),
        };
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvcutTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }
}
