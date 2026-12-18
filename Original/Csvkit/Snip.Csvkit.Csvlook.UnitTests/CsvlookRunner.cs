using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvlook.UnitTests;

/// <summary>
/// Runs csvlook over in-memory files and standard input, and captures its exit code and both outputs. The
/// <c>examples/</c> files are csvkit 2.2.0's own, byte for byte, as its <c>tests/test_utilities/test_csvlook.py</c> reads them.
/// </summary>
internal static class CsvlookRunner
{
    /// <summary>The warning agate gives when CPython's sniffer finds no delimiter (from_csv.py line 83, csv_py3.py line 152).</summary>
    internal const string SniffWarning = "agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n";

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false)
    {
        Dictionary<string, byte[]> fileSystem = new()
        {
            ["examples/dummy.csv"] = Encoding.UTF8.GetBytes("a,b,c\n1,2,3\n"),
            ["examples/dummy3.csv"] = Encoding.UTF8.GetBytes("a,b,c\n1,2,3\n1,4,5\n"),
            ["examples/blanks.csv"] = Encoding.UTF8.GetBytes("a,b,c,d,e,f\n,NA,N/A,NONE,NULL,.\n"),
            ["examples/test_precision.csv"] = Encoding.UTF8.GetBytes("a\n1.234567"),
            ["examples/sniff_limit.csv"] = Encoding.UTF8.GetBytes("a;b;c\n1;2;3\n"),
            ["examples/no_header_row3.csv"] = Encoding.UTF8.GetBytes("1,2,3\n4,5,6\n"),
            ["examples/test_utf8.csv"] = Encoding.UTF8.GetBytes("foo,bar,baz\n1,2,3\n4,5,\u02A4\n"),
            ["examples/test_utf8_bom.csv"] = Encoding.UTF8.GetBytes("\uFEFFfoo,bar,baz\n1,2,3\n4,5,\u02A4\n"),
            ["examples/test_latin1.csv"] = [.. "a,b,c\n1,2,3\n4,5,"u8, 0xA9, 0x0A],
        };
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvlookTool.Run(arguments, new StringReader(standardInput), output, error, environment);
        return (exitCode, output.ToString(), error.ToString());
    }
}
