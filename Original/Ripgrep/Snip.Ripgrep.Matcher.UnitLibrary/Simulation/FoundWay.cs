namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>A way to match that came to its end.</summary>
/// <param name="Start">Where the match starts.</param>
/// <param name="End">Where it ends.</param>
/// <param name="Trail">Where its groups start and end; null when it met none.</param>
internal readonly record struct FoundWay(int Start, int End, CaptureTrail? Trail);
