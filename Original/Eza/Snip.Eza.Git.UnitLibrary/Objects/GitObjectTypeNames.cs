namespace Snip.Eza.Git.Objects;

/// <summary>Converts between a <see cref="GitObjectType"/> and the name or pack number git writes for it.</summary>
public static class GitObjectTypeNames
{
    /// <summary>Returns the name git writes in an object's header ("commit", "tree", "blob" or "tag").</summary>
    /// <param name="type">The object type.</param>
    /// <returns>The header name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The type is not one of the four.</exception>
    public static string ToName(GitObjectType type) => type switch
    {
        GitObjectType.Commit => "commit",
        GitObjectType.Tree => "tree",
        GitObjectType.Blob => "blob",
        GitObjectType.Tag => "tag",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a git object type."),
    };

    /// <summary>Parses the type name from a loose object's header.</summary>
    /// <param name="name">The header name.</param>
    /// <returns>The object type.</returns>
    /// <exception cref="InvalidDataException">The name is not one of the four.</exception>
    public static GitObjectType FromName(string name) => name switch
    {
        "commit" => GitObjectType.Commit,
        "tree" => GitObjectType.Tree,
        "blob" => GitObjectType.Blob,
        "tag" => GitObjectType.Tag,
        _ => throw new InvalidDataException($"Unknown git object type '{name}'."),
    };

    /// <summary>Converts a pack entry's type number (1 to 4) to its object type.</summary>
    /// <param name="number">The pack entry's type number.</param>
    /// <returns>The object type.</returns>
    /// <exception cref="InvalidDataException">The number is not a whole-object type.</exception>
    public static GitObjectType FromPackNumber(int number) => number is >= 1 and <= 4
        ? (GitObjectType)number
        : throw new InvalidDataException($"Pack entry type {number} is not an object type.");
}
