namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// CPython 3.14's <c>csv</c> quoting styles, numbered as the module numbers them
/// (<c>csv.QUOTE_MINIMAL</c> is 0, <c>csv.QUOTE_NOTNULL</c> is 5).
/// </summary>
public enum CsvQuoting
{
    /// <summary><c>QUOTE_MINIMAL</c>: quote a field only when it holds a special character.</summary>
    Minimal = 0,

    /// <summary><c>QUOTE_ALL</c>: quote every field.</summary>
    All = 1,

    /// <summary><c>QUOTE_NONNUMERIC</c>: quote every non-number; read unquoted fields as floats.</summary>
    NonNumeric = 2,

    /// <summary><c>QUOTE_NONE</c>: never quote; escape special characters instead.</summary>
    None = 3,

    /// <summary><c>QUOTE_STRINGS</c>: quote every string; read unquoted fields as floats, empty ones as None.</summary>
    Strings = 4,

    /// <summary><c>QUOTE_NOTNULL</c>: quote every field but None; read empty unquoted fields as None.</summary>
    NotNull = 5,
}
