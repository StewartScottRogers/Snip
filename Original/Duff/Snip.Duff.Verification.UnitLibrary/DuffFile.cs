namespace Snip.Duff.Verification;

/// <summary>
/// One file of a duff cluster: the path as duff reports it and its size in bytes
/// (duff 0.5.2 <c>src/duff.h</c>, <c>struct File</c>).
/// </summary>
/// <param name="Path">The path, written to the report as given, or for a terminal with its control characters as text.</param>
/// <param name="Size">The size in bytes, printed by the <c>%s</c> header escape.</param>
public sealed record DuffFile(string Path, long Size);
