namespace Snip.Output.UnitTests;

/// <summary>A value the JSON line tests write through source-generated type information.</summary>
/// <param name="Path">A path.</param>
/// <param name="IsDirectory">Whether it is a directory.</param>
public sealed record JsonLineSample(string Path, bool IsDirectory);
