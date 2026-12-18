using Snip.Command.Abstractions;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit;

/// <summary>
/// <c>snip csv</c>: filter, convert and summarise CSV data. Ported from csvkit 2.2.0 (https://github.com/wireservice/csvkit).
/// The first operand names the csvkit tool (<c>snip csv csvcut -c 1 data.csv</c> runs <c>csvcut -c 1 data.csv</c>);
/// the rest are that tool's own arguments, and the tool's own output and exit code are returned (ADR-0067).
/// </summary>
public sealed class CsvkitCommand : ISnipCommand
{
    private readonly Func<SnipInvocation, CsvkitToolEnvironment> environmentFor;

    /// <summary>Initializes a new instance of the <see cref="CsvkitCommand"/> class over the process's environment, console and disk.</summary>
    public CsvkitCommand()
        : this(CsvkitProcessEnvironment.For)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CsvkitCommand"/> class over the given surroundings.</summary>
    /// <param name="environmentFor">Returns the environment variables, terminals and file system a run's tool reads.</param>
    internal CsvkitCommand(Func<SnipInvocation, CsvkitToolEnvironment> environmentFor)
    {
        this.environmentFor = environmentFor;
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

        string[] toolArguments = [.. invocation.Arguments.Skip(1)];
        return run(toolArguments, invocation.Input, invocation.Output, invocation.Error, environmentFor(invocation));
    }
}
