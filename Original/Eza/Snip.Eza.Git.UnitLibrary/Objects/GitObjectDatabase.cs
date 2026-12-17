namespace Snip.Eza.Git.Objects;

/// <summary>A repository's object database: loose objects first, then every pack in objects/pack.</summary>
public sealed class GitObjectDatabase
{
    private readonly string objectsDirectory;
    private readonly PackFile[] packs;

    /// <summary>Initializes a new instance of the <see cref="GitObjectDatabase"/> class over an objects directory.</summary>
    /// <param name="objectsDirectory">The repository's objects directory.</param>
    public GitObjectDatabase(string objectsDirectory)
    {
        ArgumentNullException.ThrowIfNull(objectsDirectory);
        this.objectsDirectory = objectsDirectory;
        packs = LoadPacks(Path.Combine(objectsDirectory, "pack"));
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
    public GitObject? Read(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        string lowerId = id.ToLowerInvariant();
        GitObject? found = LooseObjectReader.Read(objectsDirectory, lowerId);
        byte[] binaryId = Convert.FromHexString(lowerId);
        for (int index = 0; found is null && index < packs.Length; index++)
        {
            found = packs[index].Read(binaryId, ReadBase);
        }

        return found;
    }

    /// <summary>Reads the content of an object that must exist and have the given type.</summary>
    /// <param name="id">The object id as 40 hex digits.</param>
    /// <param name="type">The type the object must have.</param>
    /// <returns>The object's content.</returns>
    /// <exception cref="InvalidDataException">The object is missing or has another type.</exception>
    public byte[] ReadContent(string id, GitObjectType type)
    {
        GitObject found = Read(id) ?? throw new InvalidDataException($"Git object {id} is missing.");
        return found.Type == type
            ? found.Content
            : throw new InvalidDataException($"Git object {id} is a {GitObjectTypeNames.ToName(found.Type)}, not a {GitObjectTypeNames.ToName(type)}.");
    }

    private GitObject? ReadBase(byte[] id) => Read(Convert.ToHexStringLower(id));

    private static PackFile[] LoadPacks(string packDirectory) => Directory.Exists(packDirectory)
        ? [.. Directory.GetFiles(packDirectory, "*.idx")
            .Order(StringComparer.Ordinal)
            .Select(path => new PackFile(Path.ChangeExtension(path, ".pack"), PackIndex.Load(File.ReadAllBytes(path))))]
        : [];
}
