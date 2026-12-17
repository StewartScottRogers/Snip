using Snip.Ignore;

namespace Snip.Walk;

/// <summary>A directory a walk goes into.</summary>
/// <param name="entry">The directory's entry.</param>
/// <param name="parent">The directory it was found in, or null for a search root.</param>
/// <param name="identity">Which directory it is, read when first needed.</param>
/// <param name="ignore">The ignore rules of its entries, or null when nothing is skipped.</param>
internal sealed class WalkedDirectory(WalkEntry entry, WalkedDirectory? parent, Lazy<FileIdentity> identity, IgnoreDirectory? ignore)
{
    /// <summary>The directory's entry.</summary>
    public WalkEntry Entry => entry;

    /// <summary>The ignore rules of its entries, or null when nothing is skipped.</summary>
    public IgnoreDirectory? Ignore => ignore;

    /// <summary>The number of the file system its search root is on.</summary>
    public ulong RootFileSystem => parent?.RootFileSystem ?? identity.Value.FileSystem;

    /// <summary>The nearest directory that is <paramref name="target"/>: this one or one it was reached through. Null when none is.</summary>
    public WalkedDirectory? FindInChain(FileIdentity target)
    {
        WalkedDirectory? directory = this;
        while (directory is not null && directory.Identity != target)
        {
            directory = directory.Parent;
        }

        return directory;
    }

    private WalkedDirectory? Parent => parent;

    private FileIdentity Identity => identity.Value;
}
