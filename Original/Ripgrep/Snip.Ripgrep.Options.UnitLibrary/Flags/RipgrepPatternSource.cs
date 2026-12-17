namespace Snip.Ripgrep.Options.Flags;

/// <summary>One <c>-e</c> or <c>-f</c> flag, kept in command-line order.</summary>
/// <param name="Kind">Which flag it came from.</param>
/// <param name="Value">The pattern, or the path of the pattern file.</param>
public sealed record RipgrepPatternSource(RipgrepPatternSourceKind Kind, string Value);
