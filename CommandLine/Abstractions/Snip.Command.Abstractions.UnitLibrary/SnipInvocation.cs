namespace Snip.Command.Abstractions;

/// <summary>
/// The arguments and standard streams one run of a Snip command works with. Hosts build it from the
/// process (Snip.Console), from strings (Snip.Api) or from an MCP tool call (Snip.Mcp).
/// </summary>
/// <param name="Arguments">The command-line arguments.</param>
/// <param name="Input">Standard input.</param>
/// <param name="Output">Standard output: results only.</param>
/// <param name="Error">Standard error: diagnostics only.</param>
/// <param name="Cancellation">Cancels a long-running command.</param>
public sealed record SnipInvocation(
    IReadOnlyList<string> Arguments,
    TextReader Input,
    TextWriter Output,
    TextWriter Error,
    CancellationToken Cancellation)
{
    /// <summary>
    /// Gets a value indicating whether the command may take over the process's controlling terminal and run what its user binds to
    /// keys there. Only the console host says so (ADR-0183); a command that needs a terminal otherwise ends as if there was none.
    /// </summary>
    public bool MayUseTerminal { get; init; }
}
