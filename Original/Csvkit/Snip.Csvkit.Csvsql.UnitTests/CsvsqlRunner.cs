using System.Text;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Csvsql.Execution;

namespace Snip.Csvkit.Csvsql.UnitTests;

/// <summary>
/// Runs csvsql over in-memory files and standard input, and captures its exit code and both outputs. The fixtures
/// are csvkit 2.2.0's own <c>examples/</c> files its <c>tests/test_utilities/test_csvsql.py</c> reads.
/// </summary>
internal static class CsvsqlRunner
{
    /// <summary>The clock type inference reads today's date from: 2026-12-18.</summary>
    internal static readonly TimeProvider Clock = new FixedClock(new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero));

    /// <summary>The files csvsql can open; any other path is missing.</summary>
    internal static readonly IReadOnlyDictionary<string, byte[]> Files = new Dictionary<string, byte[]>
    {
        ["examples/dummy.csv"] = Encoding.UTF8.GetBytes("a,b,c\n1,2,3\n"),
        ["examples/testfixed_converted.csv"] = Encoding.UTF8.GetBytes(
            "text,date,integer,boolean,float,time,datetime,empty_column\n"
            + "Chicago Reader,1971-01-01,40,True,1.0,4:14:00,1971-01-01T04:14:00,\n"
            + "Chicago Sun-Times,1948-01-01,63,True,1.24,14:57:13,1948-01-01T14:57:13,\n"
            + "Chicago Tribune,1920-01-01,164,False,41800000.01,0:00:00,1920-01-01T00:00:00,\n"
            + "Row with blanks,,,,,,,\n"),
        ["examples/blanks.csv"] = Encoding.UTF8.GetBytes("a,b,c,d,e,f\n,NA,N/A,NONE,NULL,.\n"),
        ["examples/no_header_row.csv"] = Encoding.UTF8.GetBytes("1,2,3\n"),
        ["examples/empty.csv"] = [],
        ["header-only.csv"] = Encoding.UTF8.GetBytes("a,b,c\n"),
        ["skip.csv"] = Encoding.UTF8.GetBytes("# note\nname,n\nx,2\n"),
        ["names.csv"] = Encoding.UTF8.GetBytes("order,Amount\nfirst,1.5\n"),
        ["rowid.csv"] = Encoding.UTF8.GetBytes("rowid,name\n10,a\n20,b\n"),
        ["oid.csv"] = Encoding.UTF8.GetBytes("oid,name\n10,a\n20,b\n"),
    };

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false) =>
        Run(arguments, CsvsqlConnectionRunners.Default, standardInput, standardInputIsTerminal);

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, IConnectionRunner connectionRunner, string standardInput = "", bool standardInputIsTerminal = false)
    {
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, OpenFile);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvsqlTool.Run(arguments, new CsvsqlStreams(new StringReader(standardInput), output, error), environment, connectionRunner, Clock);
        return (exitCode, output.ToString(), error.ToString());
    }

    private static Stream OpenFile(string path) =>
        Files.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path);

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
