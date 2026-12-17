namespace Snip.Csvkit.Csvclean;

/// <summary>csvkit 2.2.0's <c>Error</c> dataclass (<c>csvkit/cleanup.py</c> lines 5-9): one row csvclean reports on standard error.</summary>
/// <param name="LineNumber">The line the row ended on, less one (the header's line is 1 for a whole-file error).</param>
/// <param name="Row">The row's cells as read, before any fix.</param>
/// <param name="Message">What is wrong with it.</param>
public sealed record CleanupError(long LineNumber, IReadOnlyList<object?> Row, string Message);
