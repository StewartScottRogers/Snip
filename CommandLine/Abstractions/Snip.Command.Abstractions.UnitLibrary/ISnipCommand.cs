namespace Snip.Command.Abstractions;

/// <summary>
/// One Snip subcommand, such as <c>snip find</c>, ported from one upstream utility.
/// </summary>
public interface ISnipCommand
{
    /// <summary>Gets the subcommand name typed after <c>snip</c>, such as <c>find</c>.</summary>
    string Name { get; }

    /// <summary>Gets a one-line description shown by <c>snip --help</c>.</summary>
    string Summary { get; }

    /// <summary>Gets the upstream utility this subcommand ports.</summary>
    UpstreamReference Upstream { get; }

    /// <summary>Runs the subcommand and returns its exit code.</summary>
    /// <param name="invocation">The arguments after the subcommand name, and the standard streams.</param>
    /// <returns>The process exit code.</returns>
    int Run(SnipInvocation invocation);
}
