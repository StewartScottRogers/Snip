namespace Snip.Gdu.Scanner.Archives;

/// <summary>How the contents of a file gdu browses as an archive are read, told from its name alone as gdu tells it.</summary>
internal enum ArchiveKind
{
    /// <summary>Not an archive gdu browses.</summary>
    None,

    /// <summary>A zip or jar file.</summary>
    Zip,

    /// <summary>A plain tar file.</summary>
    Tar,

    /// <summary>A tar file compressed with gzip.</summary>
    GzipTar,

    /// <summary>A tar file compressed with bzip2.</summary>
    Bzip2Tar,

    /// <summary>A tar file compressed with xz.</summary>
    XzTar,
}
