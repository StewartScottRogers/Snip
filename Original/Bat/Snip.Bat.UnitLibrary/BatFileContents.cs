namespace Snip.Bat;

/// <summary>What reading one input file gave: its bytes, or bat's error text.</summary>
/// <param name="Bytes">The file's bytes, or <see langword="null"/> on an error.</param>
/// <param name="Error">bat's message after <c>[bat error]: </c> (<c>'a.txt': ... (os error 2)</c>), or <see langword="null"/>.</param>
internal sealed record BatFileContents(byte[]? Bytes, string? Error);
