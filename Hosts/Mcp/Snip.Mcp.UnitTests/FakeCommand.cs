using Snip.Command.Abstractions;

namespace Snip.Mcp;

/// <summary>A command named <c>sample</c> that runs the delegate it is given.</summary>
internal sealed class FakeCommand(Func<ISnipCommand, SnipInvocation, int> run) : ISnipCommand
{
    public string Name => "sample";

    public string Summary => "Do a sample thing";

    public UpstreamReference Upstream { get; } = new("upstream", new Uri("https://example.org/upstream"));

    public bool IsPorted { get; init; }

    public int Run(SnipInvocation invocation) => run(this, invocation);
}
