using System.Text;

namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Reads objects from a repository's object directory: loose objects first, then each pack.
/// </summary>
/// <param name="objectsDirectory">The full path of the <c>objects</c> directory.</param>
/// <param name="files">The file-system seam.</param>
public sealed class GitObjectStore(string objectsDirectory, IGitRepositoryFiles files)
{
    private static readonly string[] LooseTypeNames = ["", "commit", "tree", "blob", "tag"];

    /// <summary>
    /// Reads a blob's content.
    /// </summary>
    /// <param name="objectId">The object name in lowercase hex.</param>
    /// <returns>The content, or <see langword="null"/> when the object is missing or not a blob.</returns>
    /// <exception cref="InvalidDataException">An object or pack is corrupt.</exception>
    /// <exception cref="IOException">A file cannot be read.</exception>
    public byte[]? ReadBlob(string objectId)
    {
        GitObject? found = Read(objectId, 0);
        return found is { Type: GitObjectType.Blob } ? found.Content : null;
    }

    /// <summary>Reads any object, or returns <see langword="null"/> when it is missing.</summary>
    internal GitObject? Read(string objectId, int depth) => ReadLoose(objectId) ?? ReadPacked(objectId, depth);

    private GitObject? ReadLoose(string objectId)
    {
        string path = Path.Combine(objectsDirectory, objectId[..2], objectId[2..]);
        if (!files.FileExists(path))
        {
            return null;
        }

        byte[] inflated = ZLibInflater.Inflate(files.ReadAllBytes(path), 0);
        int headerEnd = Array.IndexOf(inflated, (byte)0);
        string header = Encoding.ASCII.GetString(inflated, 0, Math.Max(headerEnd, 0));
        int type = Array.IndexOf(LooseTypeNames, header.Split(' ')[0]);
        return headerEnd < 0 || type < 1
            ? throw new InvalidDataException("A loose object's header is not a Git object header.")
            : new GitObject((GitObjectType)type, inflated[(headerEnd + 1)..]);
    }

    private GitObject? ReadPacked(string objectId, int depth)
    {
        byte[] name = Convert.FromHexString(objectId);
        foreach (string indexPath in files.FilesWithExtension(Path.Combine(objectsDirectory, "pack"), ".idx"))
        {
            long? offset = GitPackIndex.OffsetOf(files.ReadAllBytes(indexPath), name);
            if (offset is not null)
            {
                byte[] pack = files.ReadAllBytes(Path.ChangeExtension(indexPath, ".pack"));
                return new GitPackFile(pack, this).ReadAt(offset.Value, depth);
            }
        }

        return null;
    }
}
