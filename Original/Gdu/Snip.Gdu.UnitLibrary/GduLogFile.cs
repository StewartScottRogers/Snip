using System.Globalization;
using System.Text;
using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Scanner;

namespace Snip.Gdu;

/// <summary>
/// gdu's <c>--log-file</c>: a line for each step of the run, for each entry the scan leaves out by name or directory, and
/// for each it cannot read (ADR-0279). With gdu's default, <c>/dev/null</c>, nothing is opened or written.
/// </summary>
internal sealed class GduLogFile : IScanLog, IDisposable
{
    private readonly Action<string>? write;
    private readonly FileStream? file;
    private readonly GduOptions options;
    private readonly GduEnvironment environment;
    private readonly Lock writing = new();

    private GduLogFile(Action<string>? write, FileStream? file, GduOptions options, GduEnvironment environment)
    {
        this.write = write;
        this.file = file;
        this.options = options;
        this.environment = environment;
    }

    /// <summary>Whether the lines go anywhere.</summary>
    public bool IsWritten => write is not null;

    /// <summary>The log of a run that keeps none.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="environment">The machine.</param>
    public static GduLogFile NotWritten(GduOptions options, GduEnvironment environment) => new(null, null, options, environment);

    /// <summary>Opens the log the options name: a file, which is emptied, or <c>-</c> for standard output.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <param name="error">Go's error text when the file cannot be opened, else null.</param>
    /// <returns>The log, or null with <paramref name="error"/>.</returns>
    public static GduLogFile? Open(GduOptions options, GduEnvironment environment, SnipInvocation invocation, out string? error)
    {
        error = null;
        if (options.LogFile == "/dev/null")
        {
            return NotWritten(options, environment);
        }

        if (options.LogFile == "-")
        {
            return new GduLogFile(invocation.Output.Write, null, options, environment);
        }

        FileStream? file = GduTruncatedFile.Open(options.LogFile, environment.ScanFiles.IsWindows, out error);
        return file is null ? null : new GduLogFile(line => WriteIfPossible(file, line), file, options, environment);
    }

    /// <summary>Logs why config files were ignored, in one line, and what was ignored in the others.</summary>
    /// <param name="parsed">What reading them gave.</param>
    public void ConfigFilesRead(GduCommandLineResult parsed)
    {
        if (parsed.ConfigErrors.Count > 0)
        {
            Write("ERROR", "reading config file", ("err", string.Join('\n', parsed.ConfigErrors)));
        }

        foreach (string warning in parsed.ConfigWarnings)
        {
            Write("WARN", warning);
        }
    }

    /// <summary>Logs how many processors the run may use, when <c>--max-cores</c> says so.</summary>
    public void CoresLimited()
    {
        if (options.MaxCores > 0)
        {
            Write("INFO", "max cores", ("cores", Math.Min(options.MaxCores, environment.ProcessorCount).ToString(CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>Logs the options.</summary>
    public void OptionsParsed()
    {
        if (IsWritten)
        {
            Write("INFO", "runtime flags", ("flags", GduLogText.RuntimeFlags(options)));
        }
    }

    /// <summary>Logs the mount points <c>--no-cross</c> leaves out, a line for each root.</summary>
    /// <param name="roots">The scan's absolute roots.</param>
    /// <returns>The mount points of every root; none when nothing is logged.</returns>
    public IReadOnlyList<string> MountPointsIgnored(IReadOnlyList<string> roots)
    {
        List<string> ignored = [];
        IReadOnlyList<string> crossing = IsWritten && options.NoCross ? roots : [];
        foreach (string root in crossing)
        {
            IReadOnlyList<string> nested = ScanRoots.MountPointsBelow([root], environment.ScanFiles);
            Write("INFO", "ignoring mount points", ("paths", GoLogLine.ListValue(nested)));
            ignored.AddRange(nested);
        }

        return ignored;
    }

    /// <summary>Logs the settings the options come to.</summary>
    /// <param name="run">What the options do not say of the run.</param>
    public void SettingsResolved(GduRunFacts run)
    {
        if (IsWritten)
        {
            Write("INFO", "settings", ("settings", GduLogText.Settings(options, run)));
        }
    }

    /// <summary>Logs what is about to be scanned, or loaded from the database; nothing when a root is not there, which ends the run.</summary>
    /// <param name="roots">The absolute roots.</param>
    public void AnalysisStarts(IReadOnlyList<string> roots)
    {
        if (options.ReadFromStorage)
        {
            Write("INFO", "reading stored analysis", ("path", roots[0]));
        }
        else if (IsWritten && ScanRoots.Resolve(roots, environment.ScanFiles).Error is null)
        {
            Write("INFO", "analyzing", roots.Count == 1 ? ("path", roots[0]) : ("paths", GoLogLine.ListValue(roots)));
        }
    }

    /// <inheritdoc/>
    public void DirectoryIgnored(string fullPath) => Write("INFO", "directory ignored", ("path", fullPath));

    /// <inheritdoc/>
    public void DirectoryOnAnotherDeviceIgnored(string fullPath) => Write("INFO", "directory ignored, on another filesystem", ("path", fullPath));

    /// <inheritdoc/>
    public void FileIgnoredByName(string name)
    {
        // gdu says nothing of a file that -T leaves out for having no extension at all.
        if (options.Type.Count == 0 || name.Contains('.'))
        {
            Write("INFO", options.Type.Count > 0 ? "file excluded by type filter" : "file ignored by type", ("name", name));
        }
    }

    /// <inheritdoc/>
    public void ReadFailed(string fullPath, string error) => Write("WARN", "reading", ("path", fullPath), ("err", error));

    /// <summary>Closes the file.</summary>
    public void Dispose() => file?.Dispose();

    /// <summary>Writes a line; as in gdu, a log that can no longer be written (a full disk) does not stop the run.</summary>
    /// <param name="log">The log.</param>
    /// <param name="line">The line.</param>
    internal static void WriteIfPossible(Stream log, string line)
    {
        try
        {
            log.Write(Encoding.UTF8.GetBytes(line));
        }
        catch (Exception failure) when (failure is IOException or ObjectDisposedException)
        {
            // The listing matters more than its log; a scan the user quit may still be ending once the log is closed.
        }
    }

    private void Write(string level, string message, params IReadOnlyList<(string Key, string Value)> attributes)
    {
        if (write is null)
        {
            return;
        }

        lock (writing)
        {
            write(GoLogLine.Format(TimeZoneInfo.ConvertTime(environment.Clock.GetUtcNow(), environment.TimeZone), level, message, attributes));
        }
    }
}
