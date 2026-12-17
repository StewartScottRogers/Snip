namespace Snip.Ripgrep.Options.Flags;

/// <summary>The command line cannot be parsed; the message is ripgrep's whole error text after <c>rg: </c>.</summary>
/// <param name="message">ripgrep's error text.</param>
internal sealed class RipgrepCommandLineException(string message) : Exception(message);
