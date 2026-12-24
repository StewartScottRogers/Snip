namespace Snip.Gdu;

/// <summary>Keys <see cref="ScriptedTerminal"/> types.</summary>
/// <param name="WaitsFor">The text that has to have been shown first.</param>
/// <param name="Keys">The keys.</param>
/// <param name="OnRow">What the name in the selected row has to be by then, with the slash before a directory's; null for any row.</param>
internal sealed record ScriptedStep(string WaitsFor, string Keys, string? OnRow = null);
