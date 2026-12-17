using Snip.Command.Abstractions;

namespace Snip.Eza;

/// <summary>
/// <c>snip list</c>: list directory contents with metadata, sorting and tree views. Ported from eza (https://github.com/eza-community/eza).
/// </summary>
public sealed class EzaCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "list";

    /// <inheritdoc/>
    public string Summary => "List directory contents with metadata, sorting and tree views";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("eza", new Uri("https://github.com/eza-community/eza"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
