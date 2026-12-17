namespace Snip.Eza.Git.Objects;

/// <summary>One object read from a repository's object database: its type and its content without the header.</summary>
/// <param name="Type">The object's type.</param>
/// <param name="Content">The object's content bytes.</param>
public sealed record GitObject(GitObjectType Type, byte[] Content);
