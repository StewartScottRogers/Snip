using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvpy.UnitTests;

/// <summary>Runs csvpy over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class CsvpyRunner
{
    /// <summary>The clock <c>--agate</c>'s type inference reads today's date from: 2026-12-18.</summary>
    internal static readonly TimeProvider Clock = new FixedClock(new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero));

    /// <summary>The files csvpy can open; any other path is missing, and <c>locked.csv</c> refuses access.</summary>
    internal static readonly IReadOnlyDictionary<string, byte[]> Files = new Dictionary<string, byte[]>
    {
        ["people.csv"] = Encoding.UTF8.GetBytes("name,age\nbob,30\nAlice,25\n"),
        ["semicolon.csv"] = Encoding.UTF8.GetBytes("a;b\n2;x\n1;y\n"),
        ["ragged.csv"] = Encoding.UTF8.GetBytes("a,b\n7,2,3\n"),
        ["one-column.csv"] = Encoding.UTF8.GetBytes("a\n2\n1\n"),
        ["latin1.csv"] = [0x6E, 0x2C, 0x76, 0x0A, 0xE9, 0x2C, 0x32, 0x0A],
        ["skip.csv"] = Encoding.UTF8.GetBytes("# note\nn,v\nb,2\na,1\n"),
        ["data.bz2"] = [0x42, 0x5A, 0x68],
    };

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool standardInputIsTerminal = false) =>
        Run(arguments, OpenFile, standardInput, standardInputIsTerminal);

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, Func<string, Stream> openFile, string standardInput = "", bool standardInputIsTerminal = false)
    {
        CsvkitToolEnvironment environment = new(_ => null, standardInputIsTerminal, false, 0, openFile);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CsvpyTool.Run(arguments, new StringReader(standardInput), output, error, environment, Clock);
        return (exitCode, output.ToString(), error.ToString());
    }

    private static Stream OpenFile(string path) => path switch
    {
        "locked.csv" => throw new UnauthorizedAccessException(path),
        _ when Files.TryGetValue(path, out byte[]? bytes) => new MemoryStream(bytes),
        _ => throw new FileNotFoundException(path),
    };

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
