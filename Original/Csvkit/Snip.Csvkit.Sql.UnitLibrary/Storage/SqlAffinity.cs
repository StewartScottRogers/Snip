namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// A type affinity: the storage class a column or expression prefers (<c>datatype3.html</c> section 3, "Type
/// Affinity"). Every column has one of the five named affinities; an expression may have none (section 3.2).
/// </summary>
public enum SqlAffinity
{
    /// <summary>No affinity: an expression that is not a column, CAST or COLLATE (section 3.2). Never a column's.</summary>
    None,

    /// <summary>BLOB affinity (once called NONE): no storage class is preferred and nothing is converted.</summary>
    Blob,

    /// <summary>TEXT affinity: numbers are stored as their text.</summary>
    Text,

    /// <summary>NUMERIC affinity: well-formed numeric text becomes INTEGER or REAL, and whole REALs become INTEGER.</summary>
    Numeric,

    /// <summary>INTEGER affinity: stores as NUMERIC does; it differs only in a CAST.</summary>
    Integer,

    /// <summary>REAL affinity: as NUMERIC, then integers are forced to floating point.</summary>
    Real,
}
