using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>
/// <c>snip view</c>: display files with syntax highlighting and line decorations. Ported from bat (https://github.com/sharkdp/bat).
/// </summary>
public sealed class BatCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "view";

    /// <inheritdoc/>
    public string Summary => "Display files with syntax highlighting and line decorations";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("bat", new Uri("https://github.com/sharkdp/bat"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
