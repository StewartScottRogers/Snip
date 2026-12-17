using Snip.Command.Abstractions;

namespace Snip.Csvkit;

/// <summary>
/// <c>snip csv</c>: filter, convert and summarise CSV data. Ported from csvkit (https://github.com/wireservice/csvkit).
/// </summary>
public sealed class CsvkitCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "csv";

    /// <inheritdoc/>
    public string Summary => "Filter, convert and summarise CSV data";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("csvkit", new Uri("https://github.com/wireservice/csvkit"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
