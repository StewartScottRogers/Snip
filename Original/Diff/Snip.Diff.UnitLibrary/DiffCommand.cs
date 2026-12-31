using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// <c>snip diff</c>: compare two files line by line, in GNU diff's normal or unified format. An independent implementation from
/// GNU diffutils' manual, published algorithms and the behaviour of the pinned binary; none of diffutils' source was read (ADR-0590).
/// It only reads.
/// </summary>
public sealed class DiffCommand : ISnipCommand
{
    private const int Same = 0;
    private const int Different = 1;
    private const int Trouble = 2;

    /// <summary>Initializes a new instance of the <see cref="DiffCommand"/> class on the real disk.</summary>
    public DiffCommand()
        : this(new DiskDiffFileSystem())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiffCommand"/> class on the given file system.</summary>
    /// <param name="fileSystem">Where the operands are looked at and read.</param>
    internal DiffCommand(IDiffFileSystem fileSystem) => FileSystem = fileSystem;

    /// <inheritdoc/>
    public string Name => "diff";

    /// <inheritdoc/>
    public string Summary => "Compare two files line by line";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("diff", new Uri("https://www.gnu.org/software/diffutils/"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => DiffAiHelp.Text;

    /// <summary>Whether the run is on Windows, where the pinned diff's answers differ (ADR-0591).</summary>
    internal bool IsWindows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Reads an environment variable: the time zone and the locale.</summary>
    internal Func<string, string?> ReadVariable { get; init; } = Environment.GetEnvironmentVariable;

    /// <summary>The clock that dates what has no file time, and the local time zone.</summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>The most bytes of one text file, and the most lines, that are compared.</summary>
    internal (int Bytes, int Lines) Limits { get; init; } = (1 << 30, 50_000_000);

    private IDiffFileSystem FileSystem { get; }

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        DiffOptions options;
        try
        {
            options = new DiffOptionParser(IsWindows).Parse(invocation.Arguments);
        }
        catch (DiffTroubleException trouble)
        {
            invocation.Error.Write(trouble.Message);
            return Trouble;
        }

        try
        {
            return CompareOperands(options, invocation);
        }
        catch (DiffTroubleException trouble)
        {
            invocation.Error.Write(trouble.Message);
        }
        catch (OutOfMemoryException)
        {
            invocation.Error.Write("diff: memory exhausted\n");
        }

        return Trouble;
    }

    private int CompareOperands(DiffOptions options, SnipInvocation invocation)
    {
        // A cancelled run stops at its next read (ADR-0587).
        using CancellableCalls calls = new(invocation.Cancellation);
        DiffNames names = new(ReadVariable);
        using DiffOperands operands = new(FileSystem, names, Clock, calls, invocation.Input);
        if (operands.AreOneFile(options.Old, options.New))
        {
            return Same;
        }

        (DiffInput old, DiffInput @new) = operands.Open(options.Old, options.New, IsWindows);
        DiffContent content = new(IsWindows ? 65536 : 4096, Limits, names, invocation.Cancellation);

        // Both first blocks are read, so neither side is skipped by the first one being binary.
        if (content.IsBinary(old) | content.IsBinary(@new))
        {
            return ReportBinary(content, old, @new, names, invocation.Output);
        }

        LineSet oldLines = content.ReadLines(old);
        LineSet newLines = content.ReadLines(@new);
        IReadOnlyList<ChangedRun> runs = LineComparison.Compare(oldLines, newLines, options.Context ?? 0, invocation.Cancellation);
        if (runs.Count == 0)
        {
            return Same;
        }

        DiffByteOutput output = new(invocation.Output, invocation.Cancellation);
        Write(new DiffFiles(oldLines, newLines, runs, output), options.Context, old, @new, names);
        output.Flush();
        return Different;
    }

    private void Write(DiffFiles files, int? context, DiffInput old, DiffInput @new, DiffNames names)
    {
        if (context is not { } lines)
        {
            NormalFormat.Write(files);
            return;
        }

        DiffTimestamps timestamps = new(ReadVariable, Clock.LocalTimeZone);
        files.Output.Write($"--- {names.InHeader(old.Name)}\t{timestamps.Format(old.Modified)}\n");
        files.Output.Write($"+++ {names.InHeader(@new.Name)}\t{timestamps.Format(@new.Modified)}\n");
        UnifiedFormat.Write(files, lines);
    }

    private static int ReportBinary(DiffContent content, DiffInput old, DiffInput @new, DiffNames names, TextWriter output)
    {
        if (content.HaveSameBytes(old, @new))
        {
            return Same;
        }

        DiffByteOutput bytes = new(output, CancellationToken.None);
        bytes.Write($"Binary files {names.InMessage(old.Name)} and {names.InMessage(@new.Name)} differ\n");
        bytes.Flush();
        return Different;
    }
}
