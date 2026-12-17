using Snip.Command.Abstractions;

namespace Snip.Ripgrep;

/// <summary>
/// <c>snip search</c>: search file contents recursively for a pattern, honouring ignore files. Ported from ripgrep (https://github.com/BurntSushi/ripgrep).
/// </summary>
public sealed class RipgrepCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "search";

    /// <inheritdoc/>
    public string Summary => "Search file contents recursively for a pattern, honouring ignore files";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("ripgrep", new Uri("https://github.com/BurntSushi/ripgrep"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
