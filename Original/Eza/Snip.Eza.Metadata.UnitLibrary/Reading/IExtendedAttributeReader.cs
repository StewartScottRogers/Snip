namespace Snip.Eza.Metadata.Reading;

/// <summary>Reads an entry's extended attributes.</summary>
public interface IExtendedAttributeReader
{
    /// <summary>
    /// Reads the attributes in the order the system lists them. Measured on eza 0.23.5: an entry with one attribute that
    /// cannot be read shows none of them.
    /// </summary>
    /// <param name="path">The entry's path.</param>
    /// <param name="followLink">Whether a final symbolic link's target is read rather than the link.</param>
    /// <returns>The attributes; none when the platform or file system has none, or when one cannot be read.</returns>
    IReadOnlyList<ExtendedAttribute> Read(string path, bool followLink);
}
