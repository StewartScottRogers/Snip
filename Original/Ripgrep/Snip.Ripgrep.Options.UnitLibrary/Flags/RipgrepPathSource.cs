namespace Snip.Ripgrep.Options.Flags;

/// <summary>One path to search, or one <c>--in</c>/<c>--in0</c> file of paths, kept in command-line order.</summary>
/// <param name="Kind">Where it came from.</param>
/// <param name="Value">The path, or the path of the file of paths.</param>
public sealed record RipgrepPathSource(RipgrepPathSourceKind Kind, string Value);
