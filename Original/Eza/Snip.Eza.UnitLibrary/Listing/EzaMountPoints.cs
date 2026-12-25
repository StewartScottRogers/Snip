using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.UnixPaths;

namespace Snip.Eza.Listing;

/// <summary>
/// Finds the file system mounted on an entry. Measured on eza 0.23.5 (Linux): a symbolic link answers for what it leads to,
/// a path reached through links or <c>..</c> for where it really is, and of several mounts on one path the last one made.
/// </summary>
/// <param name="reader">Reads the mounts, once, the first time an entry is asked about.</param>
/// <param name="linkTargets">Tells a link that leads somewhere from a broken one.</param>
/// <param name="identityOf">Resolves every symbolic link in the path of a file or directory that exists.</param>
internal sealed class EzaMountPoints(IMountPointReader reader, ILinkTargetMetadataReader linkTargets, Func<string, string> identityOf)
{
    private readonly Lazy<Dictionary<string, MountPoint>> mountsByPath = new(() =>
    {
        Dictionary<string, MountPoint> mounts = new(StringComparer.Ordinal);
        foreach (MountPoint mount in reader.Read())
        {
            mounts[mount.Path] = mount;
        }

        return mounts;
    });

    private readonly Dictionary<string, string> identitiesByDirectory = new(StringComparer.Ordinal);

    /// <summary>Returns the file system mounted on an entry.</summary>
    /// <param name="kind">The entry's own kind.</param>
    /// <param name="path">The entry's path.</param>
    /// <returns>The mount, or <see langword="null"/> for none and for a broken link.</returns>
    public MountPoint? On(EntryKind kind, string path)
    {
        if (mountsByPath.Value.Count == 0)
        {
            return null;
        }

        string full = Path.TrimEndingDirectorySeparator(PathFiles.FullPath(path));
        string? identity = kind == EntryKind.Symlink ? TargetIdentity(full) : EntryIdentity(full);
        return identity is null ? null : mountsByPath.Value.GetValueOrDefault(identity);
    }

    // Path.Exists is true for links that lead to each other, which identityOf would follow for ever.
    private string? TargetIdentity(string linkPath) => linkTargets.Read(linkPath) is not null ? identityOf(linkPath) : null;

    // Only the directory can hold links here, and a listing's entries share it.
    private string EntryIdentity(string fullPath)
    {
        if (Path.GetDirectoryName(fullPath) is not { } directory)
        {
            return fullPath;
        }

        if (!identitiesByDirectory.TryGetValue(directory, out string? identity))
        {
            identity = identityOf(directory);
            identitiesByDirectory.Add(directory, identity);
        }

        return Path.Join(identity, Path.GetFileName(fullPath));
    }
}
