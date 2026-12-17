namespace Snip.Duff.Grouping;

/// <summary>The message digest duff compares file contents with (its <c>-d</c> option).</summary>
public enum DuffDigestAlgorithm
{
    /// <summary>SHA-1, duff's default.</summary>
    Sha1,

    /// <summary>SHA-256.</summary>
    Sha256,

    /// <summary>SHA-384.</summary>
    Sha384,

    /// <summary>SHA-512.</summary>
    Sha512,
}
