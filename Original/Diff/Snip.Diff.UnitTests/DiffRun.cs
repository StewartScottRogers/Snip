using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Diff;

// A run of the command on files held in memory, with a fixed clock, zone and locale.
internal sealed class DiffRun : IDiffFileSystem
{
    public static readonly DateTime Written = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);

    public Dictionary<string, byte[]> Files { get; } = [];

    public HashSet<string> Directories { get; } = [];

    public Dictionary<string, Exception> Failures { get; } = [];

    public Dictionary<string, string> Variables { get; } = new() { ["TZ"] = "UTC0" };

    public bool Windows { get; init; }

    public (int Bytes, int Lines) Limits { get; init; } = (1 << 20, 1 << 16);

    public DiffRun With(string path, string content)
    {
        Files[path] = Encoding.UTF8.GetBytes(content);
        return this;
    }

    public (int ExitCode, string Output, string Error) Run(params string[] arguments) => RunWithInput(string.Empty, arguments);

    public (int ExitCode, string Output, string Error) RunWithInput(string input, params string[] arguments)
    {
        using StringReader reader = new(input);
        return RunOn(reader, CancellationToken.None, arguments);
    }

    public (int ExitCode, string Output, string Error) RunOn(TextReader input, CancellationToken cancellation, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = Command().Run(new SnipInvocation(arguments, input, output, error, cancellation));
        return (exitCode, output.ToString(), error.ToString());
    }

    public DiffCommand Command() => new(this)
    {
        IsWindows = Windows,
        ReadVariable = name => Variables.GetValueOrDefault(name),
        Clock = new FixedClock(),
        Limits = Limits,
    };

    public bool IsDirectory(string path) => Directories.Contains(path);

    public bool Exists(string path) => Directories.Contains(path) || Files.ContainsKey(path) || Failures.ContainsKey(path);

    public (Stream Content, DateTime ModifiedUtc) Open(string path) =>
        Failures.TryGetValue(path, out Exception? failure) ? throw failure
        : Files.TryGetValue(path, out byte[]? content) ? (new MemoryStream(content), Written)
        : throw new FileNotFoundException();

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
