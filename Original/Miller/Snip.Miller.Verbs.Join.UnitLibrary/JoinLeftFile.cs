namespace Snip.Miller.Verbs.Join;

/// <summary>The left file join reads, and how.</summary>
/// <param name="FileName">The file name given to <c>-f</c>.</param>
/// <param name="FormatFlags">The main input flags given after <c>join</c>, in order with their arguments, which apply on top of the main options.</param>
public sealed record JoinLeftFile(string FileName, IReadOnlyList<string> FormatFlags);
