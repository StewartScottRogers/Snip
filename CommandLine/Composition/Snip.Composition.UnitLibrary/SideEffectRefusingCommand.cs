using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Composition;

/// <summary>
/// A command that may read but never writes a file, starts a program or opens the terminal, whatever its arguments,
/// configuration files and environment say (ADR-0213). The refusal is <see cref="SideEffectGate"/>'s, below argument parsing.
/// </summary>
/// <param name="command">The command to limit.</param>
/// <param name="limit">The sentence that ends the summary and says what is refused, without its full stop.</param>
internal sealed class SideEffectRefusingCommand(ISnipCommand command, string limit) : ISnipCommand
{
    /// <summary>The exit code of a run that was refused something, whatever the port made of the refusal.</summary>
    internal const int RefusedExitCode = SnipExitCodes.UsageError;

    /// <inheritdoc/>
    public string Name => command.Name;

    /// <inheritdoc/>
    public string Summary => $"{command.Summary}. {limit}";

    /// <inheritdoc/>
    public UpstreamReference Upstream => command.Upstream;

    /// <inheritdoc/>
    public bool IsPorted => command.IsPorted;

    /// <inheritdoc/>
    public string AiHelp => command.AiHelp;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();
        int exitCode = RefusedExitCode;
        try
        {
            exitCode = command.Run(invocation);
        }
        catch (Exception) when (scope.FirstRefusal is not null)
        {
            // The refusal ended the run; it is reported below.
        }

        if (scope.FirstRefusal is not string refusal)
        {
            return exitCode;
        }

        invocation.Error.Write($"snip {command.Name}: {refusal}; the snip command line allows it\n");
        return RefusedExitCode;
    }
}
