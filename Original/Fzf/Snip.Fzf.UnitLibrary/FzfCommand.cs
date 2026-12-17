using Snip.Command.Abstractions;

namespace Snip.Fzf;

/// <summary>
/// <c>snip fuzzy</c>: rank lines by fuzzy match against a query. Ported from fzf (https://github.com/junegunn/fzf).
/// </summary>
public sealed class FzfCommand : ISnipCommand
{
    /// <inheritdoc/>
    public string Name => "fuzzy";

    /// <inheritdoc/>
    public string Summary => "Rank lines by fuzzy match against a query";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("fzf", new Uri("https://github.com/junegunn/fzf"));

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
}
