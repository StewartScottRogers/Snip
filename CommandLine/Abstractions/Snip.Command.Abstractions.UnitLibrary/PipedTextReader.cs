namespace Snip.Command.Abstractions;

/// <summary>
/// A text that a host's caller gave as standard input. A command takes it as input that was piped to it, also when it is
/// empty. <see cref="NoStandardInputReader"/> stands for no standard input.
/// </summary>
/// <param name="text">The text, which may be empty.</param>
public sealed class PipedTextReader(string text) : StringReader(text);
