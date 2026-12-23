namespace Snip.Csvkit.In2csv.Xls;

/// <summary>xlrd's cell types (<c>biffh.py</c>), but for the blank cells it leaves out without <c>formatting_info</c>.</summary>
internal enum XlsCellType
{
    /// <summary>No cell: <c>XL_CELL_EMPTY</c>, an empty string.</summary>
    Empty,

    /// <summary><c>XL_CELL_TEXT</c>, a string.</summary>
    Text,

    /// <summary><c>XL_CELL_NUMBER</c>, a float.</summary>
    Number,

    /// <summary><c>XL_CELL_DATE</c>, a float in a date format.</summary>
    Date,

    /// <summary><c>XL_CELL_BOOLEAN</c>, the int 0 or 1.</summary>
    Boolean,

    /// <summary><c>XL_CELL_ERROR</c>, an error's int code.</summary>
    Error,
}

/// <summary>One cell.</summary>
/// <param name="Type">Its type.</param>
/// <param name="Value">A <see cref="string"/>, a <see cref="double"/> or a <see cref="System.Numerics.BigInteger"/>.</param>
internal readonly record struct XlsCell(XlsCellType Type, object Value)
{
    /// <summary>Gets what a position with no cell holds.</summary>
    public static XlsCell Empty { get; } = new(XlsCellType.Empty, string.Empty);
}
