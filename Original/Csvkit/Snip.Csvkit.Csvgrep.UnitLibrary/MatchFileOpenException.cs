namespace Snip.Csvkit.Csvgrep;

/// <summary>argparse's <c>ArgumentTypeError</c> from <c>FileType('r')</c>: the <c>-f</c> file cannot be opened.</summary>
/// <param name="message">The message, as <c>FileType</c> words it.</param>
public sealed class MatchFileOpenException(string message) : Exception(message);
