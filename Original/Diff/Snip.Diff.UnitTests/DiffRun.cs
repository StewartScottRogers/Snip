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

    public Dictionary<string, DiffEntry> Entries { get; } = [];

    public Dictionary<string, Exception> ListFailures { get; } = [];

    public Dictionary<string, string> Variables { get; } = new() { ["TZ"] = "UTC0" };

    public Dictionary<string, string> Links { get; } = [];

    public FakePager Pager { get; } = new();

    public bool Windows { get; init; }

    public bool Terminal { get; set; }

    public long MostPaddingHeld { get; set; } = 1 << 30;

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
        IsTerminal = _ => Terminal,
        MostPaddingHeld = MostPaddingHeld,
        Pager = Pager,
    };

    public DiffRun Link(string path, string target)
    {
        Links[path] = target;
        return this;
    }

    public string? LinkTarget(string path) => Links.GetValueOrDefault(path);

    public bool IsDirectory(string path) => Directories.Contains(path);

    public bool Exists(string path) => Directories.Contains(path) || Files.ContainsKey(path) || Failures.ContainsKey(path);

    public DiffEntry Look(string path)
    {
        if (Entries.TryGetValue(path, out DiffEntry entry))
        {
            return entry;
        }

        if (Failures.TryGetValue(path, out Exception? failure))
        {
            throw failure;
        }

        return Directories.Contains(path) ? new DiffEntry(DiffEntryKind.Directory, Identity(path), 0)
            : Files.TryGetValue(path, out byte[]? content) ? new DiffEntry(DiffEntryKind.File, Identity(path), content.Length)
            : throw new FileNotFoundException();
    }

    public IEnumerable<string> List(string path)
    {
        if (ListFailures.TryGetValue(path, out Exception? failure))
        {
            throw failure;
        }

        string start = path.TrimEnd('/') + "/";
        return Files.Keys.Concat(Directories).Concat(Failures.Keys).Concat(Entries.Keys).Concat(Links.Keys)
            .Where(name => name.StartsWith(start, StringComparison.Ordinal) && name.Length > start.Length && !name[start.Length..].Contains('/'))
            .Select(name => name[start.Length..])
            .Distinct()
            .Reverse();
    }

    public DiffRun Folder(params string[] paths)
    {
        Directories.UnionWith(paths);
        return this;
    }

    private static Walk.FileIdentity Identity(string path) => new(1, (ulong)path.GetHashCode(StringComparison.Ordinal));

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
