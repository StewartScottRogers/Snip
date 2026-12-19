using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvjson.UnitTests;

/// <summary>Runs csvjson over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvjsonRunner
{
    /// <summary>The warning agate gives when it cannot sniff a dialect (agate/csv_py3.py line 152, from agate/table/from_csv.py line 83).</summary>
    internal const string SniffWarning =
        "agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n";

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false)
    {
        Dictionary<string, byte[]> fileSystem = new()
        {
            ["data.csv"] = Encoding.UTF8.GetBytes("a,b,c\n1,x,true\n2.5,,false\n"),
            ["geo.csv"] = Encoding.UTF8.GetBytes("id,name,lat,lon\n1,Alpha,10.5,-20.25\n2,Beta,11,-21\n"),
            ["skip.csv"] = Encoding.UTF8.GetBytes("# note\na,b\n1,2\n"),
            ["latin1.csv"] = [0x61, 0x2C, 0x62, 0x0A, 0xE9, 0x2C, 0x31, 0x0A],
            ["semicolon.csv"] = Encoding.UTF8.GetBytes("a;b\n1;2\n"),
            ["geo0.csv"] = Encoding.UTF8.GetBytes("id,lat,lon\n1,0,5\n"),
            ["geom.csv"] = Encoding.UTF8.GetBytes("id,lat,lon,geom\n1,1,2,\"{\"\"type\"\": \"\"Point\"\", \"\"coordinates\"\": [3, 4]}\"\n"),
            ["props.csv"] = Encoding.UTF8.GetBytes("id,kind,n,f,lat,lon\n7,Point,0,false,1,2\n"),
            ["delta.csv"] = Encoding.UTF8.GetBytes("s,lat,lon\n5 minutes,1,2\n"),
            ["text.csv"] = Encoding.UTF8.GetBytes("lat,lon\nabc,2\n"),
            ["null.csv"] = Encoding.UTF8.GetBytes("lat,lon\n1,\n"),
        };
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvjsonTool.Run(arguments, new StringReader(standardInput), output, error, environment, new FixedTimeProvider());
        return (exitCode, output.ToString(), error.ToString());
    }

    /// <summary>A clock fixed at 2026-12-18 00:00 UTC, so relative dates read the same on every run.</summary>
    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 18, 0, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
