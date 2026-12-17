namespace Snip.Duff.Grouping;

/// <summary>A file entry with duff's comparison state (<c>struct File</c> in duff.h): its sample, digest and status.</summary>
/// <param name="entry">The file entry.</param>
internal sealed class DuffCandidate(DuffFileEntry entry)
{
    /// <summary>Gets the file entry.</summary>
    public DuffFileEntry Entry => entry;

    /// <summary>Gets or sets a value indicating whether a read of the file failed (duff's <c>INVALID</c>).</summary>
    public bool IsInvalid { get; set; }

    /// <summary>Gets or sets a value indicating whether the file is already in a cluster (duff's <c>REPORTED</c>).</summary>
    public bool IsReported { get; set; }

    /// <summary>Gets or sets the file's first bytes, up to the sample size, once read (duff's <c>SAMPLED</c>).</summary>
    public byte[]? Sample { get; set; }

    /// <summary>Gets or sets the digest of the whole file, once computed (duff's <c>HASHED</c>).</summary>
    public byte[]? Digest { get; set; }
}
