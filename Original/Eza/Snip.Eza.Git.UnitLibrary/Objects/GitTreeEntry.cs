namespace Snip.Eza.Git.Objects;

/// <summary>One entry of a tree object.</summary>
/// <param name="Mode">The entry's mode, read as octal (0o100644, 0o100755, 0o120000, 0o40000, 0o160000).</param>
/// <param name="Name">The entry's name within its directory.</param>
/// <param name="Id">The id of the blob, tree or commit the entry points at, as 40 lowercase hex digits.</param>
public sealed record GitTreeEntry(int Mode, string Name, string Id);
