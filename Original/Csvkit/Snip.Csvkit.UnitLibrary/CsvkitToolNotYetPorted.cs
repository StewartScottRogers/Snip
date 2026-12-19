using Snip.Command.Abstractions;

namespace Snip.Csvkit;

/// <summary>
/// One csvkit tool not yet ported, named <c>csv &lt;tool&gt;</c> so <see cref="NotYetPorted.Report"/> writes
/// <c>snip csv &lt;tool&gt;: not yet ported from csvkit.</c>
/// </summary>
/// <param name="command">The <c>snip csv</c> command the tool belongs to.</param>
/// <param name="toolName">The csvkit tool's name, such as <c>csvsql</c>.</param>
internal sealed class CsvkitToolNotYetPorted(ISnipCommand command, string toolName) : ISnipCommand
{
    /// <inheritdoc/>
    public string Name { get; } = $"{command.Name} {toolName}";

    /// <inheritdoc/>
    public string Summary => command.Summary;

    /// <inheritdoc/>
    public UpstreamReference Upstream => command.Upstream;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
