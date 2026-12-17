namespace Snip.Miller.Options;

/// <summary>The decompression Miller applies to its input files.</summary>
public enum MillerFileInputEncoding
{
    /// <summary>Decided by each file's name suffix (the default).</summary>
    Default,

    /// <summary>Gzip (<c>--gzin</c>).</summary>
    Gzip,

    /// <summary>Zlib (<c>--zin</c>).</summary>
    Zlib,

    /// <summary>Bzip2 (<c>--bz2in</c>).</summary>
    Bzip2,

    /// <summary>Zstandard (<c>--zstdin</c>).</summary>
    Zstd,
}
