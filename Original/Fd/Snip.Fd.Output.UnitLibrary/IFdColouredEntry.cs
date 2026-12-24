namespace Snip.Fd.Output;

/// <summary>
/// What <see cref="FdColourTable"/> asks about an entry to colour it. It asks only what its entries need, so an
/// implementation reads the disk when a member is called and not before.
/// </summary>
public interface IFdColouredEntry
{
    /// <summary>Gets the entry's name without its parent, or <see langword="null"/> when it is not valid Unicode: fd matches no suffix to it.</summary>
    string? Name { get; }

    /// <summary>Gets what kind of entry it is; a followed link is its target's kind.</summary>
    FdFileKind Kind { get; }

    /// <summary>Gets the Unix permission bits, set-user-ID, set-group-ID and sticky included; 0 when unknown.</summary>
    int Mode { get; }

    /// <summary>Gets how many hard links the file has; 1 when unknown.</summary>
    long HardLinkCount { get; }

    /// <summary>Gets a value indicating whether a link leads to something that can be reached.</summary>
    bool LinkLeadsSomewhere { get; }
}
