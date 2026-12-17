using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>
/// <c>snip data</c>: transform records in CSV, TSV, JSON and other formats. Ported from Miller (https://github.com/johnkerl/miller).
/// </summary>
public sealed class MillerCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "data";

    /// <inheritdoc/>
    public string Summary => "Transform records in CSV, TSV, JSON and other formats";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("Miller", new Uri("https://github.com/johnkerl/miller"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
