using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvstack.UnitTests;

/// <summary>Runs csvstack over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvstackRunner
{
    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false)
    {
        Dictionary<string, byte[]> fileSystem = new()
        {
            ["a.csv"] = Encoding.UTF8.GetBytes("a,b\n1,2\n"),
            ["b.csv"] = Encoding.UTF8.GetBytes("b,c\n3,4\n"),
            ["dir/c.csv"] = Encoding.UTF8.GetBytes("a,b\n5,6\n"),
            [@"dir\d.csv"] = Encoding.UTF8.GetBytes("a,b\n5,6\n"),
            ["C:e.csv"] = Encoding.UTF8.GetBytes("a,b\n7,8\n"),
            ["a\rb.csv"] = Encoding.UTF8.GetBytes("a,b\n1,2\n"),
            ["a\u0001b.csv"] = Encoding.UTF8.GetBytes("a,b\n1,2\n"),
            ["skip.csv"] = Encoding.UTF8.GetBytes("# note\nx,y\n7,8\n"),
            ["long.csv"] = Encoding.UTF8.GetBytes("a\n1,2\n"),
            ["blank.csv"] = Encoding.UTF8.GetBytes("\na\n"),
            ["semicolon.csv"] = Encoding.UTF8.GetBytes("a;b\n1;2\n"),
            ["latin1.csv"] = [0x61, 0x0A, 0xE9, 0x0A],
        };
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvstackTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }
}
