namespace Snip.Duff.Grouping;

/// <summary>A file duff could not read while comparing it; duff warns <c>path: reason</c> unless <c>-q</c> is given, and leaves the file out.</summary>
/// <param name="Path">The path of the file.</param>
/// <param name="Error">The exception the read failed with.</param>
public sealed record DuffReadFailure(string Path, Exception Error);
