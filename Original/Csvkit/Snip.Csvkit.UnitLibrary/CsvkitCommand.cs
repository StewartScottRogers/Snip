using Snip.Command.Abstractions;
using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit;

/// <summary>
/// <c>snip csv</c>: filter, convert and summarise CSV data. Ported from csvkit 2.2.0 (https://github.com/wireservice/csvkit).
/// The first operand names the csvkit tool (<c>snip csv csvcut -c 1 data.csv</c> runs <c>csvcut -c 1 data.csv</c>);
/// the rest are that tool's own arguments, and the tool's own output and exit code are returned (ADR-0067).
/// On Windows the tool's arguments are first expanded as csvkit expands them there: <c>~</c>, environment variables and wildcards (ADR-0175).
/// </summary>
public sealed class CsvkitCommand : ISnipCommand
{
    private readonly Func<SnipInvocation, CsvkitToolEnvironment> environmentFor;
    private readonly IArgumentFileSystem argumentFileSystem;
    private readonly bool isWindows;

    /// <summary>Initializes a new instance of the <see cref="CsvkitCommand"/> class over the process's environment, console and disk.</summary>
    public CsvkitCommand()
        : this(CsvkitProcessEnvironment.For, new DiskArgumentFileSystem(), OperatingSystem.IsWindows())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CsvkitCommand"/> class over the given surroundings.</summary>
    /// <param name="environmentFor">Returns the environment variables, terminals and file system a run's tool reads.</param>
    /// <param name="argumentFileSystem">The file system wildcard arguments are matched against on Windows.</param>
    /// <param name="isWindows">Whether the platform is Windows, where csvkit expands its own arguments.</param>
    internal CsvkitCommand(Func<SnipInvocation, CsvkitToolEnvironment> environmentFor, IArgumentFileSystem argumentFileSystem, bool isWindows)
    {
        this.environmentFor = environmentFor;
        this.argumentFileSystem = argumentFileSystem;
        this.isWindows = isWindows;
    }

    /// <inheritdoc/>
    public string Name => "csv";

    /// <inheritdoc/>
    public string Summary => "Filter, convert and summarise CSV data";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("csvkit", new Uri("https://github.com/wireservice/csvkit"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => CsvkitAiHelp.Text;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        if (invocation.Arguments.Count == 0)
        {
            return CsvkitToolUsage.ReportMissingTool(invocation.Error);
        }

        string toolName = invocation.Arguments[0];
        if (!CsvkitTools.ByName.TryGetValue(toolName, out CsvkitToolRun? run))
        {
            return CsvkitToolUsage.ReportUnknownTool(invocation.Error, toolName);
        }

        if (run is null)
        {
            return NotYetPorted.Report(new CsvkitToolNotYetPorted(this, toolName), invocation);
        }

        CsvkitToolEnvironment environment = environmentFor(invocation);
        WindowsArgumentExpander expander = new(environment.ReadEnvironmentVariable, argumentFileSystem);
        IReadOnlyList<string> toolArguments = expander.Expand([.. invocation.Arguments.Skip(1)], isWindows);
        return run(toolArguments, invocation.Input, invocation.Output, invocation.Error, environment);
    }
}
