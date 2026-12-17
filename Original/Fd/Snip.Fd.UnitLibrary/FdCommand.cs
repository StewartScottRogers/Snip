using Snip.Command.Abstractions;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c>: find files and directories by name, type, size and time, honouring ignore files. Ported from fd (https://github.com/sharkdp/fd).
/// </summary>
public sealed class FdCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "find";

    /// <inheritdoc/>
    public string Summary => "Find files and directories by name, type, size and time, honouring ignore files";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("fd", new Uri("https://github.com/sharkdp/fd"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
