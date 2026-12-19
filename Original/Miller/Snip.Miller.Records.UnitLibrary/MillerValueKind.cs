namespace Snip.Miller.Records;

/// <summary>The type of a Miller value, as Miller's <c>typeof</c> names it.</summary>
public enum MillerValueKind
{
    /// <summary>No value at all: a field the record does not have (<c>absent</c>).</summary>
    Absent,

    /// <summary>The empty string (<c>empty</c>).</summary>
    Empty,

    /// <summary>The result of an operation Miller cannot carry out (<c>error</c>).</summary>
    Error,

    /// <summary>Text that is not a number (<c>string</c>).</summary>
    String,

    /// <summary>A 64-bit signed integer (<c>int</c>).</summary>
    Int,

    /// <summary>A 64-bit floating-point number (<c>float</c>).</summary>
    Float,

    /// <summary>True or false, made only by the DSL, never inferred from text (<c>boolean</c>).</summary>
    Boolean,

    /// <summary>An ordered map from names to values (<c>map</c>).</summary>
    Map,

    /// <summary>A list of values (<c>array</c>).</summary>
    Array,

    /// <summary>JSON's <c>null</c>, made only by reading JSON (<c>null</c>). It prints as <c>null</c>.</summary>
    Null,

    /// <summary>A byte sequence, made by the DSL's <c>bytes</c> and its kin (<c>bytes</c>). It prints as lowercase hex.</summary>
    Bytes,

    /// <summary>
    /// A function value, made only by the DSL: a function literal, or a named function read as a local
    /// (<c>funct</c>). It prints as the function's name.
    /// </summary>
    Function,
}
