namespace Snip.Jq.Options;

/// <summary>What <see cref="IJqArgumentFileReader"/> read: the file's bytes, or why it could not be opened.</summary>
public sealed class JqArgumentFileContent
{
    private JqArgumentFileContent(byte[]? bytes, string? openFailure)
    {
        Bytes = bytes;
        OpenFailure = openFailure;
    }

    /// <summary>Gets the file's bytes, or <see langword="null"/> when it could not be opened.</summary>
    public byte[]? Bytes { get; }

    /// <summary>
    /// Gets why the file could not be opened, as the C library's <c>strerror</c> words it (<c>No such file or
    /// directory</c>; on Windows a directory is <c>Permission denied</c>, elsewhere jq says <c>It's a directory</c>),
    /// or <see langword="null"/> when it was read.
    /// </summary>
    public string? OpenFailure { get; }

    /// <summary>Makes the content of a file that was read.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The content.</returns>
    public static JqArgumentFileContent FromBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return new JqArgumentFileContent(bytes, null);
    }

    /// <summary>Makes the content of a file that could not be opened.</summary>
    /// <param name="reason">Why, as <c>strerror</c> words it.</param>
    /// <returns>The content.</returns>
    public static JqArgumentFileContent FromOpenFailure(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return new JqArgumentFileContent(null, reason);
    }
}
