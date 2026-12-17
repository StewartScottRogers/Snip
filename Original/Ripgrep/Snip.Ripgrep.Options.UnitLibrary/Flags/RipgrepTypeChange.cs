namespace Snip.Ripgrep.Options.Flags;

/// <summary>One file type flag, kept in command-line order for the file type part to apply.</summary>
/// <param name="Kind">Which flag it came from.</param>
/// <param name="Value">The flag's value, unparsed.</param>
public sealed record RipgrepTypeChange(RipgrepTypeChangeKind Kind, string Value);
