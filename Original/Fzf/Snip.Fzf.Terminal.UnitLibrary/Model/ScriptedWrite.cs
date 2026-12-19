namespace Snip.Fzf.Terminal.Model;

/// <summary>One write a <see cref="ScriptedTerminal"/> recorded.</summary>
/// <param name="Bytes">A copy of the bytes written.</param>
/// <param name="Size">The terminal's size when they were written.</param>
public sealed record ScriptedWrite(byte[] Bytes, TerminalSize Size);
