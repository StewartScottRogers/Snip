namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// The five storage classes every SQLite value has (<c>datatype3.html</c> section 2, "Storage Classes and Datatypes").
/// They are declared in SQLite's sort order (section 4.1): NULL, then numbers, then TEXT, then BLOB.
/// </summary>
public enum SqlStorageClass
{
    /// <summary>The NULL value.</summary>
    Null,

    /// <summary>A signed 64-bit integer.</summary>
    Integer,

    /// <summary>An 8-byte IEEE floating point number.</summary>
    Real,

    /// <summary>A text string.</summary>
    Text,

    /// <summary>A blob of bytes, stored exactly as input.</summary>
    Blob,
}
