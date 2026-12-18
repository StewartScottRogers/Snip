using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvstat.UnitTests;

/// <summary>Runs csvstat over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvstatRunner
{
    /// <summary>The clock csvstat reads today's date from: 2026-12-18.</summary>
    internal static readonly TimeProvider Clock = new FixedClock(new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero));

    /// <summary>people.csv: a Text, a Number and a Date column with a null each, and a Number column of four values.</summary>
    internal const string People = "name,age,joined,score\nbob,30,2020-01-05,1.5\nAlice,25,2019-03-01,2.25\ncarol,,2021-07-09,1000\ndave,25,,-3\n";

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false)
    {
        Dictionary<string, byte[]> fileSystem = new()
        {
            ["people.csv"] = Encoding.UTF8.GetBytes(People),
            ["semicolon.csv"] = Encoding.UTF8.GetBytes("a;b\n2;x\n1;y\n"),
            ["latin1.csv"] = [0x6E, 0x2C, 0x76, 0x0A, 0xE9, 0x2C, 0x32, 0x0A, 0x61, 0x2C, 0x31, 0x0A],
            ["skip.csv"] = Encoding.UTF8.GetBytes("# note\nn,v\nb,2\na,1\n"),
        };
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, path => fileSystem.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvstatTool.Run(arguments, new StringReader(standardInput), output, error, environment, Clock);
        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
