namespace Snip.Fzf.Finder.History;

/// <summary>
/// The <c>--history</c> file cannot be used. fzf prints the message on standard error and exits with code 2 before it
/// takes the terminal.
/// </summary>
/// <param name="message">fzf's message, without a line end.</param>
public sealed class FzfHistoryException(string message) : Exception(message);
