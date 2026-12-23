namespace Snip.Gdu.Options;

/// <summary>What the <c>settings</c> of gdu's log say of a run beyond its options.</summary>
/// <param name="InTerminalUi">Whether the run shows the terminal UI.</param>
/// <param name="OutputIsTerminal">Whether standard output is a terminal.</param>
/// <param name="IgnoresByPattern">Whether the options give any pattern of directories to ignore.</param>
/// <param name="IgnoredMountPoints">The mount points below the roots that <c>--no-cross</c> leaves out.</param>
public sealed record GduRunFacts(bool InTerminalUi, bool OutputIsTerminal, bool IgnoresByPattern, IReadOnlyList<string> IgnoredMountPoints);
