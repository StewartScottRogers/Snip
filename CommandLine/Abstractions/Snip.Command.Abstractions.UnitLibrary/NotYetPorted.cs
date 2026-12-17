namespace Snip.Command.Abstractions;

/// <summary>
/// The answer of a command whose port has not started: a clear message on standard error and
/// <see cref="SnipExitCodes.UsageError"/>, so nothing is ever described as working before it does.
/// </summary>
public static class NotYetPorted
{
    /// <summary>Writes the not-yet-ported message for <paramref name="command"/>.</summary>
    /// <param name="command">The command that was run.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <returns><see cref="SnipExitCodes.UsageError"/>.</returns>
    public static int Report(ISnipCommand command, SnipInvocation invocation)
    {
        invocation.Error.WriteLine($"snip {command.Name}: not yet ported from {command.Upstream.Name}.");
        return SnipExitCodes.UsageError;
    }
}
