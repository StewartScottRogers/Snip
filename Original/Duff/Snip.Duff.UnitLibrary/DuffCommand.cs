using Snip.Command.Abstractions;
using Snip.Duff.Grouping;
using Snip.Duff.Verification;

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

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        DuffOptions options = new();
        // A C program sees each argument up to its first NUL.
        int? exitCode = new DuffOptionParser(invocation.Output, invocation.Error).Parse([.. invocation.Arguments.Select(DuffNameInput.EndAtNul)], options);
        if (exitCode is not null)
        {
            return exitCode.Value;
        }

        try
        {
            ReportDuplicates(invocation, options);
            return 0;
        }
        catch (DuffFatalException fatal)
        {
            DuffMessages.Warn(invocation.Error, fatal.Message);
            return 1;
        }
    }

    // duffdriver.c process_args and process_clusters.
    private void ReportDuplicates(SnipInvocation invocation, DuffOptions options)
    {
        IEnumerable<string> paths = options.Operands.Count > 0
            ? options.Operands
            : new DuffNameInput(fileSystem, OperatingSystem.IsWindows()).ReadNames(invocation.Input, options.Terminator);
        IReadOnlyList<DuffFileEntry> entries = new DuffPathCollector(options, fileSystem, invocation.Error, OperatingSystem.IsWindows()).Collect(paths);

        string header = options.HeaderFormat!;
        DuffCandidateGrouper grouper = new(ToGroupingOptions(options, header), contents, failure => WarnReadFailure(invocation.Error, options, failure));

        byte[] digest = [];
        ClusterReport report = new(new ClusterReportOptions(header, options.Excess, options.NullTerminate), _ => digest);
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

    private static void WarnReadFailure(TextWriter error, DuffOptions options, DuffReadFailure failure)
    {
        if (!options.Quiet)
        {
            DuffMessages.Warn(error, $"{failure.Path}: {DuffErrorText.Describe(failure.Error)}");
        }
    }
}
