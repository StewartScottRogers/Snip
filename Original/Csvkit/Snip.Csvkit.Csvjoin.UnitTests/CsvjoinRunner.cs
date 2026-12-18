using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvjoin.UnitTests;

/// <summary>Runs csvjoin over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvjoinRunner
{
    internal const string SniffWarning = "agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n";

    private static readonly Dictionary<string, byte[]> FileSystem = new()
    {
        ["a.csv"] = Encoding.UTF8.GetBytes("id,name\n1,alice\n2,bob\n3,carol\n"),
        ["b.csv"] = Encoding.UTF8.GetBytes("id,age\n1,30\n2,40\n4,50\n"),
        ["c.csv"] = Encoding.UTF8.GetBytes("key,city\n1,Paris\n3,Rome\n"),
        ["dup.csv"] = Encoding.UTF8.GetBytes("a,a,\n4,2,3\n"),
        ["x.csv"] = Encoding.UTF8.GetBytes("x,x2\n5,2\n"),
        ["y.csv"] = Encoding.UTF8.GetBytes("x,z\n3,4\n"),
        ["types.csv"] = Encoding.UTF8.GetBytes("n,b,d,dt,x\n1.50,TRUE,2020-01-02,2020-01-02 03:04:05,na\n"),
        ["semicolon.csv"] = Encoding.UTF8.GetBytes("a;b\n5;2\n"),
        ["skip.csv"] = Encoding.UTF8.GetBytes("# note\nid,x\n5,z\n"),
        ["blankhead.csv"] = Encoding.UTF8.GetBytes("\n5,2\n"),
        ["one.csv"] = Encoding.UTF8.GetBytes("a\n1\n"),
        ["long.csv"] = Encoding.UTF8.GetBytes("a\n1,2\n"),
        ["latin1.csv"] = [0x61, 0x0A, 0xE9, 0x0A],
        ["empty.csv"] = [],
    };

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false, Dictionary<string, string>? files = null)
    {
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => Open(path, files));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvjoinTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }

    private static MemoryStream Open(string path, Dictionary<string, string>? files)
    {
        if (files is not null && files.TryGetValue(path, out string? text))
        {
            return new MemoryStream(Encoding.UTF8.GetBytes(text));
        }

        return FileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path);
    }
}
