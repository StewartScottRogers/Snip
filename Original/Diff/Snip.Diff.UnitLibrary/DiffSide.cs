namespace Snip.Diff;

/// <summary>One side of a comparison, not yet opened.</summary>
/// <param name="Path">The path.</param>
/// <param name="Absent">Whether nothing is there and it is compared as an empty file or directory.</param>
internal readonly record struct DiffSide(string Path, bool Absent = false);
