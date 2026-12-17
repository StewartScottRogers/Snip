using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>
/// <c>snip disk</c>: analyse disk usage by directory. Ported from gdu (https://github.com/dundee/gdu).
/// </summary>
public sealed class GduCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "disk";

    /// <inheritdoc/>
    public string Summary => "Analyse disk usage by directory";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("gdu", new Uri("https://github.com/dundee/gdu"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
