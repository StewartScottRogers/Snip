using Snip.Command.Abstractions;

namespace Snip.Jq;

/// <summary>
/// <c>snip json</c>: query and transform JSON with the jq language. Ported from jq (https://github.com/jqlang/jq).
/// </summary>
public sealed class JqCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "json";

    /// <inheritdoc/>
    public string Summary => "Query and transform JSON with the jq language";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("jq", new Uri("https://github.com/jqlang/jq"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
