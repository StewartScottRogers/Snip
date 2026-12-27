using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Report.Devices;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.ExclusiveUsage;
using Snip.Gdu.Tui;
using Snip.StandardStreams;
using Snip.UnixPaths;
using Snip.UserSettings;

namespace Snip.Gdu;

/// <summary>What <c>snip disk</c> reads from the machine, each through a seam tests replace.</summary>
/// <param name="ConfigFiles">The config files and home directory.</param>
/// <param name="ScanFiles">The file system scanned.</param>
/// <param name="Clock">The current time, for the age filters and the export's timestamp.</param>
/// <param name="TimeZone">The local time zone a <c>YYYY-MM-DD</c> filter day is read in.</param>
/// <param name="OutputIsTerminal">Whether a run's standard output is an interactive terminal.</param>
/// <param name="ProcessorCount">The machine's processor count.</param>
/// <param name="OpenAnalysisFile">Opens a JSON export at a path (<c>-f</c>), given whether the machine is Windows.</param>
/// <param name="NewOutputFile">Gives the <c>-o</c> file on disk at a path as given.</param>
/// <param name="ReadVariable">Reads an environment variable (<c>BLOCK_SIZE</c>, <c>BLOCKSIZE</c>, <c>NO_COLOR</c>, <c>TERM</c>), null when it is not set.</param>
/// <param name="Terminal">What the terminal UI needs of the machine.</param>
internal sealed record GduEnvironment(
    IGduConfigFileSystem ConfigFiles,
    IScanFileSystem ScanFiles,
    TimeProvider Clock,
    TimeZoneInfo TimeZone,
    Func<SnipInvocation, bool> OutputIsTerminal,
    int ProcessorCount,
    Func<string, bool, JsonAnalysisInput> OpenAnalysisFile,
    Func<string, GduOutputFile> NewOutputFile,
    Func<string, string?> ReadVariable,
    TuiMachine Terminal)
{
    /// <summary>What opens an archive to browse it, from its absolute path, as a stream that can seek.</summary>
    public Func<string, Stream> OpenArchive { get; init; } = ScanOptions.OpenOnDisk;

    /// <summary>Makes what measures <c>--exclusive-size</c> for one scan, or gives null on Windows, where gdu ignores the option.</summary>
    public Func<ISharedUsageMeter?> NewSharedUsageMeter { get; init; } = SystemSharedUsageMeter.ForThisMachine;

    /// <summary>The mounted disks <c>--show-disks</c> lists.</summary>
    public IMountedDiskReader MountedDisks { get; init; } = SystemMountedDisks.ForThisMachine();

    /// <summary>Reads a run's arguments again with each byte that is not UTF-8 kept, or gives them back as they are (ADR-0423).</summary>
    public Func<IReadOnlyList<string>, IReadOnlyList<string>> KeepArgumentBytes { get; init; } = ProcessArguments.WithBytesKept;

    /// <summary>Gives the working directory's path by its bytes (ADR-0468).</summary>
    public Func<string> WorkingDirectory { get; init; } = PathFiles.WorkingDirectory;

    /// <summary>Whether a run's standard error is an interactive terminal, whatever its standard output is.</summary>
    public Func<SnipInvocation, bool> ErrorIsTerminal { get; init; } =
        invocation => IsTerminal(invocation.Error, Console.Error, Console.IsErrorRedirected);

    /// <summary>The real machine this process runs on.</summary>
    public static GduEnvironment ForThisMachine()
    {
        bool windows = OperatingSystem.IsWindows();
        SystemScanFileSystem disk = new();
        Func<string, string?> readVariable = UserSettingsGate.ReadVariable;
        return new GduEnvironment(
            new SystemGduConfigFileSystem(windows, readVariable, File.ReadAllText),
            disk,
            TimeProvider.System,
            TimeZoneInfo.Local,
            invocation => IsTerminal(invocation.Output, Console.Out, Console.IsOutputRedirected),
            Environment.ProcessorCount,
            JsonAnalysisFile.Open,
            path => new GduOutputFile(path, windows, disk),
            readVariable,
            TuiMachine.ForThisMachine());
    }

    /// <summary>Writes lines to standard error; when that is a terminal, the control characters within each are written as text (ADR-0415).</summary>
    /// <param name="invocation">The run's streams.</param>
    /// <param name="lines">The lines, without the line feed that ends each.</param>
    internal void WriteErrorLines(SnipInvocation invocation, IReadOnlyList<string> lines)
    {
        bool isTerminal = ErrorIsTerminal(invocation);
        foreach (string line in lines)
        {
            PathBytesOutput.Write(invocation.Error, (isTerminal ? ControlCharacterText.Format(line) : line) + "\n");
        }
    }

    /// <summary>Whether <paramref name="output"/> is the console's own standard output, or error, and that is not redirected.</summary>
    /// <param name="output">The run's standard output or error.</param>
    /// <param name="consoleOutput">The process's console writer for that stream.</param>
    /// <param name="consoleIsRedirected">Whether the process's stream is redirected.</param>
    internal static bool IsTerminal(TextWriter output, TextWriter consoleOutput, bool consoleIsRedirected) =>
        ReferenceEquals(output, consoleOutput) && !consoleIsRedirected;
}
