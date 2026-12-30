using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Duff.Grouping;
using Snip.Duff.Verification;
using Snip.StandardStreams;
using Snip.UnixPaths;

namespace Snip.Duff;

/// <summary>
/// <c>snip duplicates</c>: report groups of files with identical contents. An altered C# port of
/// duff 0.5.2 (https://github.com/elmindreda/duff, Copyright (c) 2005 Camilla Berglund, zlib/libpng
/// licence), not the original software: it parses duff's options, collects the files, groups them
/// with <see cref="DuffCandidateGrouper"/> and prints each cluster with <see cref="ClusterReport"/>.
/// </summary>
public sealed class DuffCommand : ISnipCommand
{
    private readonly IDuffFileSystem fileSystem;
    private readonly IDuffFileContents contents;

    /// <summary>Initializes a new instance of the <see cref="DuffCommand"/> class on the real disk.</summary>
    public DuffCommand()
        : this(new DiskDuffFileSystem())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DuffCommand"/> class on the given file system.</summary>
    /// <param name="disk">The file system to walk and read.</param>
    internal DuffCommand(DiskDuffFileSystem disk)
        : this(disk, disk)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DuffCommand"/> class on the given seams.</summary>
    /// <param name="fileSystem">Where paths are examined and directories listed.</param>
    /// <param name="contents">Where file contents are read.</param>
    internal DuffCommand(IDuffFileSystem fileSystem, IDuffFileContents contents)
    {
        this.fileSystem = fileSystem;
        this.contents = contents;
    }

    /// <inheritdoc/>
    public string Name => "duplicates";

    /// <inheritdoc/>
    public string Summary => "Report groups of files with identical contents";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("duff", new Uri("https://github.com/elmindreda/duff"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => DuffAiHelp.Text;

    /// <summary>Whether a run's standard output is a terminal.</summary>
    internal Func<TextWriter, bool> OutputIsTerminal { get; init; } = output => IsTerminal(output, Console.Out, Console.IsOutputRedirected);

    /// <summary>Whether a run's standard error is a terminal, whatever its standard output is.</summary>
    internal Func<TextWriter, bool> ErrorIsTerminal { get; init; } = error => IsTerminal(error, Console.Error, Console.IsErrorRedirected);

    /// <summary>Whether the run is on Windows, where a name is text rather than bytes.</summary>
    internal bool IsWindows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Gives the arguments with the bytes that are not UTF-8 kept, where the process has them.</summary>
    internal Func<IReadOnlyList<string>, IReadOnlyList<string>> KeepArgumentBytes { get; init; } = ProcessArguments.WithBytesKept;

    /// <summary>Whether a run's standard output takes the bytes of a name that is not UTF-8, as only the process's own does.</summary>
    internal Func<TextWriter, bool> OutputTakesBytes { get; init; } = PathBytesOutput.TakesBytes;

    /// <summary>Writes text that may hold the bytes of a name that is not UTF-8.</summary>
    internal Action<TextWriter, string> WriteText { get; init; } = PathBytesOutput.Write;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        DuffOptions options = new();
        DuffMessageWriter messages = new(invocation.Error, ErrorIsTerminal(invocation.Error), !IsWindows, WriteText);
        // A C program sees each argument up to its first NUL.
        int? exitCode = new DuffOptionParser(invocation.Output, messages).Parse([.. KeepArgumentBytes(invocation.Arguments).Select(DuffNameInput.EndAtNul)], options);
        if (exitCode is not null)
        {
            return exitCode.Value;
        }

        try
        {
            ReportDuplicates(invocation, options, messages);
            return 0;
        }
        catch (DuffFatalException fatal)
        {
            messages.Warn(fatal.Message);
            return 1;
        }
    }

    // The files duff reads, each read of which looks at the run's cancellation.
    private sealed class CancellableContents(IDuffFileContents contents, CancellableCalls calls) : IDuffFileContents
    {
        public Stream OpenRead(string path) => calls.Own(contents.OpenRead(path));
    }

    // duffdriver.c process_args and process_clusters.
    private void ReportDuplicates(SnipInvocation invocation, DuffOptions options, DuffMessageWriter messages)
    {
        // A cancelled run stops at its next name, path or read of a file (ADR-0587).
        using CancellableCalls calls = new(invocation.Cancellation);
        IEnumerable<string> paths = options.Operands.Count > 0
            ? options.Operands
            : new DuffNameInput(fileSystem, IsWindows).ReadNames(calls.Watch(invocation.Input), options.Terminator);
        bool writesBytes = OutputTakesBytes(invocation.Output);
        IReadOnlyList<DuffFileEntry> entries = new DuffPathCollector(options, fileSystem, messages, IsWindows, writesBytes, invocation.Cancellation).Collect(paths);

        string header = options.HeaderFormat!;
        DuffCandidateGrouper grouper = new(ToGroupingOptions(options, header), new CancellableContents(contents, calls), failure => WarnReadFailure(messages, options, failure));

        byte[] digest = [];
        ClusterReportOptions reportOptions = new(header, options.Excess, options.NullTerminate, OutputIsTerminal(invocation.Output))
        {
            NamesHoldBytes = !IsWindows,
            WriteText = WriteText,
        };
        ClusterReport report = new(reportOptions, _ => digest);
        foreach (DuffCluster cluster in grouper.GroupClusters(entries))
        {
            digest = [.. cluster.Digest ?? []];
            report.Write(invocation.Output, [.. cluster.Files.Select(file => new DuffFile(file.Path, file.Size))], cluster.Index);
        }
    }

    // report_cluster computes a digest only for a header it prints that uses one.
    private static DuffGroupingOptions ToGroupingOptions(DuffOptions options, string header) => new()
    {
        IgnoreEmpty = options.IgnoreEmpty,
        Physical = options.Physical,
        Thorough = options.Thorough,
        SampleLimit = options.SampleLimit,
        DigestAlgorithm = options.DigestAlgorithm,
        IncludeDigest = !options.Excess && ClusterHeader.UsesDigest(header),
    };

    private static void WarnReadFailure(DuffMessageWriter messages, DuffOptions options, DuffReadFailure failure)
    {
        if (!options.Quiet)
        {
            messages.Warn($"{failure.Path}: {DuffErrorText.Describe(failure.Error)}");
        }
    }

    /// <summary>
    /// Tells whether a run writes a stream to the terminal of this process. The .NET API and the MCP server give a run writers of their own,
    /// so for them it never does.
    /// </summary>
    /// <param name="writer">The run's standard output or error.</param>
    /// <param name="consoleWriter">The process's console writer for that stream.</param>
    /// <param name="consoleIsRedirected">Whether the process's stream is a file or a pipe.</param>
    /// <returns><see langword="true"/> at a terminal.</returns>
    internal static bool IsTerminal(TextWriter writer, TextWriter consoleWriter, bool consoleIsRedirected) =>
        ReferenceEquals(writer, consoleWriter) && !consoleIsRedirected;
}
