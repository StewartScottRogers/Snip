using Snip.Command.Abstractions;
using Snip.Gdu.Report.Devices;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.ExclusiveUsage;

namespace Snip.Gdu;

/// <summary>
/// A machine for <see cref="GduCommand"/>'s tests: Gdu.md's fixture t at /work/t on an in-memory disk
/// (directories of 0 bytes, files using twice their size), a fixed clock and 4 processors.
/// </summary>
internal sealed class GduTestMachine
{
    public static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    public GduTestMachine(bool windows = false)
    {
        Disk = new InMemoryScanFileSystem(windows)
            .AddDirectory("/work")
            .AddDirectory("/work/t")
            .AddDirectory("/work/t/a")
            .AddFile("/work/t/a/one.txt", 1000)
            .AddDirectory("/work/t/a/b")
            .AddFile("/work/t/a/b/two.json", 5000)
            .AddDirectory("/work/t/c")
            .AddFile("/work/t/c/x.yaml", 1)
            .AddDirectory("/work/t/.h")
            .AddFile("/work/t/.h/h.txt", 300);
    }

    public InMemoryScanFileSystem Disk { get; }

    public FixedTimeProvider Clock { get; } = new(Now);

    public FakeConfigFileSystem ConfigFiles { get; } = new();

    public bool OutputIsTerminal { get; set; }

    public bool ErrorIsTerminal { get; set; }

    /// <summary>How many times the command asked a Windows console to act on escapes.</summary>
    public int ConsoleEscapesEnabled { get; private set; }

    public ScriptedTerminal Terminal { get; } = new();

    public IMountedDiskReader MountedDisks { get; init; } = new LinuxMountedDiskReader(_ => string.Empty, _ => default);

    public Func<ISharedUsageMeter?> NewSharedUsageMeter { get; init; } = () => null;

    public Dictionary<string, string> Variables { get; } = new(StringComparer.Ordinal);

    public Func<string, bool, JsonAnalysisInput> OpenAnalysisFile { get; set; } =
        (path, _) => new JsonAnalysisInput(false, () => new JsonImportOutcome(null, $"opening input file: open {path}: no such file or directory"));

    /// <summary>Reads the arguments again by their bytes; by default they stay as they are.</summary>
    public Func<IReadOnlyList<string>, IReadOnlyList<string>> KeepArgumentBytes { get; init; } = arguments => arguments;

    public GduCommand Command() => new(Environment());

    public GduEnvironment Environment() => new(
        ConfigFiles,
        Disk,
        Clock,
        TimeZoneInfo.Utc,
        _ => OutputIsTerminal,
        4,
        OpenAnalysisFile,
        path => new GduOutputFile(path, Disk.IsWindows, new SystemScanFileSystem()),
        name => Variables.GetValueOrDefault(name),
        Terminal.Machine)
    {
        OpenArchive = Disk.OpenFile,
        MountedDisks = MountedDisks,
        NewSharedUsageMeter = NewSharedUsageMeter,
        KeepArgumentBytes = KeepArgumentBytes,
        ErrorIsTerminal = _ => ErrorIsTerminal,
        EnableConsoleEscapes = () => ConsoleEscapesEnabled++,
    };

    public (int ExitCode, string Output, string Error) Run(params string[] arguments) => RunWithInput(string.Empty, arguments);

    public (int ExitCode, string Output, string Error) RunWithInput(string input, params string[] arguments)
    {
        using StringReader reader = new(input);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = Command().Run(new SnipInvocation(arguments, reader, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }
}
