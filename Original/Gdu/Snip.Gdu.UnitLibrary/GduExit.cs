using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>gdu's exit codes: 0 on success, 1 after printing <c>Error: </c> and the reason on standard error.</summary>
internal static class GduExit
{
    /// <summary>The run did what it was asked.</summary>
    public const int Success = 0;

    /// <summary>Every error gdu reports.</summary>
    public const int Error = 1;

    /// <summary>Prints <c>Error: </c> and the message on standard error.</summary>
    /// <param name="environment">The machine.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <param name="lines">The lines of gdu's message, nearly always one. A line feed within one belongs to a path it quotes.</param>
    /// <returns><see cref="Error"/>.</returns>
    public static int Failure(GduEnvironment environment, SnipInvocation invocation, params IReadOnlyList<string> lines)
    {
        environment.WriteErrorLines(invocation, [$"Error: {lines[0]}", .. lines.Skip(1)]);
        return Error;
    }
}
