using System.Text;
using Snip.Eza.Git.Files;

namespace Snip.Eza.Git.Objects;

/// <summary>Reads HEAD and resolves refs through loose ref files and then packed-refs.</summary>
public static class GitReferenceReader
{
    private const string SymbolicPrefix = "ref: ";
    private const int HexIdLength = 40;
    private const int MaximumSymbolicDepth = 6;

    /// <summary>Reads the repository's HEAD: the branch it finally names and that branch's commit, or a detached commit id.</summary>
    /// <param name="location">The repository.</param>
    /// <returns>The head.</returns>
    /// <exception cref="InvalidDataException">HEAD or a ref on the way is malformed, or symbolic refs nest too deeply.</exception>
    public static GitHead ReadHead(GitRepositoryLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        string head = GitFileReader.ReadSmallText(Path.Combine(location.GitDirectory, "HEAD")) ?? throw new InvalidDataException("HEAD is missing.");
        if (SymbolicTarget(head) is not string referenceName)
        {
            return new GitHead(null, ReadId(head));
        }

        string? id = Follow(location, ref referenceName);
        return new GitHead(GitReferenceName.Shorten(referenceName), id);
    }

    /// <summary>Resolves a ref name such as "refs/heads/main" to an object id, following symbolic refs; <see langword="null"/> when the ref does not exist.</summary>
    /// <param name="location">The repository.</param>
    /// <param name="referenceName">The full ref name.</param>
    /// <returns>The object id the ref holds, or <see langword="null"/>.</returns>
    /// <exception cref="InvalidDataException">A name or a ref is malformed, or symbolic refs point at each other more deeply than eza follows.</exception>
    public static string? Resolve(GitRepositoryLocation location, string referenceName)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(referenceName);
        return Follow(location, ref referenceName);
    }

    // Leaves the name of the last ref on the way, which is the branch eza shows.
    private static string? Follow(GitRepositoryLocation location, ref string referenceName)
    {
        for (int depth = 0; depth < MaximumSymbolicDepth; depth++)
        {
            string? value = ReadReference(location, referenceName);
            if (value is null || SymbolicTarget(value) is not string target)
            {
                return value is null ? null : ReadId(value);
            }

            referenceName = target;
        }

        throw new InvalidDataException($"Symbolic refs nest deeper than {MaximumSymbolicDepth} at '{referenceName}'.");
    }

    private static string? ReadReference(GitRepositoryLocation location, string referenceName) =>
        GitReferenceName.IsValid(referenceName)
            ? ReadLooseReference(location, referenceName) ?? ReadPackedReference(location, referenceName)
            : throw new InvalidDataException($"'{referenceName}' is not a ref's name.");

    private static string? SymbolicTarget(string content) =>
        content.StartsWith(SymbolicPrefix, StringComparison.Ordinal) ? content[SymbolicPrefix.Length..].TrimEnd() : null;

    // Measured: what follows the id after white space is not read.
    private static string ReadId(string content)
    {
        bool holdsId = content.Length >= HexIdLength
            && content.AsSpan(0, HexIdLength).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0
            && (content.Length == HexIdLength || char.IsWhiteSpace(content[HexIdLength]));
        return holdsId ? content[..HexIdLength].ToLowerInvariant() : throw new InvalidDataException("A ref holds no object id.");
    }

    // Branches and tags are the common directory's, also in a linked working tree. A directory of the ref's name holds other
    // refs, such as refs/heads/main/x, and is no ref itself.
    private static string? ReadLooseReference(GitRepositoryLocation location, string referenceName)
    {
        string path = Path.Combine(location.CommonDirectory, referenceName);
        return Directory.Exists(path) ? null : GitFileReader.ReadSmallText(path);
    }

    private static string? ReadPackedReference(GitRepositoryLocation location, string referenceName)
    {
        string? found = null;
        foreach (string line in Encoding.UTF8.GetString(GitFileReader.Read(Path.Combine(location.CommonDirectory, "packed-refs")) ?? []).Split('\n'))
        {
            // A line that starts with a hash is the heading and one with a caret the commit of the tag above it. Every line is checked.
            if (line.AsSpan().IndexOfAny('#', '^') != 0 && line.Length > 0)
            {
                string id = ReadId(line);
                found = line.AsSpan(HexIdLength).Trim().SequenceEqual(referenceName) ? id : found;
            }
        }

        return found;
    }
}
