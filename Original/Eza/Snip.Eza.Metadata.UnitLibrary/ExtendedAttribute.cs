namespace Snip.Eza.Metadata;

/// <summary>One extended attribute of an entry on Linux or macOS.</summary>
/// <param name="Name">The attribute's name, with its namespace on Linux (<c>user.comment</c>).</param>
/// <param name="Value">The attribute's bytes.</param>
public sealed record ExtendedAttribute(string Name, ReadOnlyMemory<byte> Value);
