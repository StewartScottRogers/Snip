using Snip.Command.Abstractions;

namespace Snip.Duff;

/// <summary>
/// <c>snip duplicates</c>: report groups of files with identical contents. Ported from duff (https://github.com/elmindreda/duff).
/// </summary>
public sealed class DuffCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "duplicates";

    /// <inheritdoc/>
    public string Summary => "Report groups of files with identical contents";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("duff", new Uri("https://github.com/elmindreda/duff"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
