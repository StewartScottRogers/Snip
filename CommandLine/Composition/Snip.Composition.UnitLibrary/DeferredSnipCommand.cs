using Snip.Command.Abstractions;

namespace Snip.Composition;

/// <summary>
/// A command that is made when something besides its name is first asked of it, so that listing the commands and looking one up
/// by name loads no port's library (ADR-0522).
/// </summary>
/// <param name="name">The command's name, the same as the made command's.</param>
/// <param name="create">Makes the command. It is the only code that names the port's types, and it runs at most once.</param>
internal sealed class DeferredSnipCommand(string name, Func<ISnipCommand> create) : ISnipCommand
{
    private readonly Lazy<ISnipCommand> command = new(create);

    /// <inheritdoc/>
    public string Name => name;

    /// <summary>Gets the command itself, making it the first time.</summary>
    internal ISnipCommand Made => command.Value;

    /// <inheritdoc/>
    public string Summary => Made.Summary;

    /// <inheritdoc/>
    public UpstreamReference Upstream => Made.Upstream;

    /// <inheritdoc/>
    public bool IsPorted => Made.IsPorted;

    /// <inheritdoc/>
    public string AiHelp => Made.AiHelp;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation) => Made.Run(invocation);
}
