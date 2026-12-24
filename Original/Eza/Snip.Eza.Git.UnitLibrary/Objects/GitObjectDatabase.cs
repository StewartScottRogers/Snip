using System.Text;
using Snip.Eza.Git.Files;

namespace Snip.Eza.Git.Objects;

/// <summary>
/// A repository's object database: loose objects first, then every pack in objects/pack, then the same in the object
/// directories that objects/info/alternates names. A pack whose index or trailer does not fit it is passed over.
/// </summary>
public sealed class GitObjectDatabase
{
    private const int MaximumAlternateDepth = 5;
    private readonly List<string> objectsDirectories = [];
    private readonly Lazy<PackFile[]> packs;

    /// <summary>Initializes a new instance of the <see cref="GitObjectDatabase"/> class over an objects directory.</summary>
    /// <param name="objectsDirectory">The repository's objects directory.</param>
    public GitObjectDatabase(string objectsDirectory)
    {
        ArgumentNullException.ThrowIfNull(objectsDirectory);
        AddWithAlternates(objectsDirectory, depth: 0);
        packs = new Lazy<PackFile[]>(() => [.. objectsDirectories.SelectMany(LoadPacks)]);
    }

    /// <summary>Opens the object database of a repository.</summary>
    /// <param name="location">The repository.</param>
    /// <returns>The object database.</returns>
    public static GitObjectDatabase Open(GitRepositoryLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return new GitObjectDatabase(Path.Combine(location.CommonDirectory, "objects"));
    }

    /// <summary>Reads the object with this id, or <see langword="null"/> when the database does not hold it.</summary>
    /// <param name="id">The object id as 40 hex digits.</param>
    /// <returns>The object, or <see langword="null"/>.</returns>
    /// <exception cref="InvalidDataException">The object is malformed or its bytes do not give its id.</exception>
    public GitObject? Read(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        string lowerId = id.ToLowerInvariant();
        GitObject? found = Read(lowerId, referenceDepth: 0);
        return found is null || GitObjectHasher.Hash(found.Type, found.Content) == lowerId
            ? found
            : throw new InvalidDataException($"Git object {id} does not match its id.");
    }

    /// <summary>Reads the content of an object that must exist and have the given type.</summary>
    /// <param name="id">The object id as 40 hex digits.</param>
    /// <param name="type">The type the object must have.</param>
    /// <returns>The object's content.</returns>
    /// <exception cref="InvalidDataException">The object is missing or has another type.</exception>
    public byte[] ReadContent(string id, GitObjectType type) =>
        ReadContentOrNull(id, type) ?? throw new InvalidDataException($"Git object {id} is missing.");

    /// <summary>Reads the content of an object that must have the given type, or returns <see langword="null"/> when the database does not hold it.</summary>
    /// <param name="id">The object id as 40 hex digits.</param>
    /// <param name="type">The type the object must have.</param>
    /// <returns>The object's content, or <see langword="null"/>.</returns>
    /// <exception cref="InvalidDataException">The object has another type.</exception>
    public byte[]? ReadContentOrNull(string id, GitObjectType type)
    {
        GitObject? found = Read(id);
        return found is null || found.Type == type
            ? found?.Content
            : throw new InvalidDataException($"Git object {id} is a {GitObjectTypeNames.ToName(found.Type)}, not a {GitObjectTypeNames.ToName(type)}.");
    }

    private static IEnumerable<PackFile> LoadPacks(string objectsDirectory)
    {
        string packDirectory = Path.Combine(objectsDirectory, "pack");
        return Directory.Exists(packDirectory)
            ? Directory.GetFiles(packDirectory, "*.idx").Order(StringComparer.Ordinal).Select(PackFile.OpenOrNull).OfType<PackFile>()
            : [];
    }

    private GitObject? Read(string id, int referenceDepth)
    {
        GitObject? found = objectsDirectories.Select(directory => LooseObjectReader.Read(directory, id)).FirstOrDefault(loose => loose is not null);
        byte[] binaryId = Convert.FromHexString(id);
        for (int index = 0; found is null && index < packs.Value.Length; index++)
        {
            found = packs.Value[index].Read(binaryId, referenceDepth, (baseId, depth) => Read(Convert.ToHexStringLower(baseId), depth));
        }

        return found;
    }

    private static IEnumerable<string> AlternatesOf(string objectsDirectory)
    {
        byte[] alternates = GitFileReader.Read(Path.Combine(objectsDirectory, "info", "alternates"), GitFileReader.SmallFileLimit) ?? [];
        return Encoding.UTF8.GetString(alternates)
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line[0] != '#')
            .Select(line => GitPathInRepository.Resolve(objectsDirectory, line))
            .OfType<string>();
    }

    private void AddWithAlternates(string objectsDirectory, int depth)
    {
        if (depth > MaximumAlternateDepth || objectsDirectories.Contains(objectsDirectory))
        {
            return;
        }

        objectsDirectories.Add(objectsDirectory);
        foreach (string alternate in AlternatesOf(objectsDirectory))
        {
            AddWithAlternates(alternate, depth + 1);
        }
    }
}
