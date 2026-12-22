namespace Snip.Fzf.Actions.Commands;

/// <summary>A command <c>execute</c>, <c>execute-multi</c> or <c>execute-silent</c> runs while the finder waits.</summary>
/// <param name="Command">The command, its placeholders replaced.</param>
/// <param name="IsSilent">
/// Whether the command runs without the terminal: its standard input, output and error are the null device and the
/// screen stays. Otherwise the finder suspends the screen, and the command reads the terminal and writes to the
/// finder's standard output and standard error, each replaced by the terminal when it is redirected (measured).
/// </param>
public sealed record FzfExecuteRequest(string Command, bool IsSilent);
