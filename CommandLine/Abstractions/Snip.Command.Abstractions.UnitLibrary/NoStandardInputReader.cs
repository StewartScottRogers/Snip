namespace Snip.Command.Abstractions;

/// <summary>
/// What a host gives a command as standard input when its caller gave none: there is nothing to read. A command that does
/// something else at a terminal than with piped input takes it as a terminal where nothing is typed (ADR-0583).
/// </summary>
public sealed class NoStandardInputReader() : StringReader(string.Empty);
