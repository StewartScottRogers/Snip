namespace Snip.Duff.Grouping;

/// <summary>The duff options that change how files are grouped into clusters.</summary>
public sealed record DuffGroupingOptions
{
    /// <summary>Gets a value indicating whether empty files are left out (<c>-z</c>).</summary>
    public bool IgnoreEmpty { get; init; }

    /// <summary>Gets a value indicating whether entries sharing a device and inode count once (<c>-p</c>).</summary>
    public bool Physical { get; init; }

    /// <summary>Gets a value indicating whether files are compared byte by byte instead of by digest (<c>-t</c>).</summary>
    public bool Thorough { get; init; }

    /// <summary>Gets the size from which files are first compared on a 4096-byte sample (<c>-l</c>, default 0).</summary>
    public long SampleLimit { get; init; }

    /// <summary>Gets the digest that compares file contents (<c>-d</c>, default SHA-1).</summary>
    public DuffDigestAlgorithm DigestAlgorithm { get; init; } = DuffDigestAlgorithm.Sha1;

    /// <summary>Gets a value indicating whether each cluster carries its first file's digest, as duff computes it when the cluster header shows <c>%d</c>.</summary>
    public bool IncludeDigest { get; init; }
}
