namespace Snip.Mcp;

/// <summary>
/// Ends a command that has written more than its tool call may return (ADR-0348). It is not an <see cref="IOException"/>,
/// which a command may take for a failure to read a file and carry on after.
/// </summary>
internal sealed class OutputLimitPassedException() : Exception("The command wrote more than one tool call may return.");
