namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// One Git object, inflated (and, from a pack, with its deltas applied).
/// </summary>
/// <param name="Type">The object's kind.</param>
/// <param name="Content">The object's content, without the loose object header.</param>
public sealed record GitObject(GitObjectType Type, byte[] Content);
