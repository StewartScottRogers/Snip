namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>The classes of Unicode's line breaking (UAX #14) that <see cref="LineBreakClasses"/> tells apart, named as there.</summary>
internal enum LineBreakClass
{
    /// <summary>AL: letters and most symbols.</summary>
    Alphabetic,

    /// <summary>NU: digits.</summary>
    Numeric,

    /// <summary>SP: the space.</summary>
    Space,

    /// <summary>BK, CR, LF and NL: a break follows whatever comes next.</summary>
    Mandatory,

    /// <summary>BA: a break may follow.</summary>
    BreakAfter,

    /// <summary>BB: a break may come before.</summary>
    BreakBefore,

    /// <summary>B2: a break may come before and after.</summary>
    BreakBoth,

    /// <summary>HY: the hyphen-minus.</summary>
    Hyphen,

    /// <summary>CL: closing punctuation.</summary>
    ClosePunctuation,

    /// <summary>CP: closing parenthesis and bracket.</summary>
    CloseParenthesis,

    /// <summary>EX: exclamation and question marks.</summary>
    Exclamation,

    /// <summary>IS: separators within numbers.</summary>
    InfixSeparator,

    /// <summary>SY: the solidus.</summary>
    Solidus,

    /// <summary>OP: opening punctuation.</summary>
    OpenPunctuation,

    /// <summary>OP that is wide, which may break from a letter before it.</summary>
    WideOpenPunctuation,

    /// <summary>QU: quotation marks.</summary>
    Quotation,

    /// <summary>PR: what comes before a number.</summary>
    Prefix,

    /// <summary>PO: what comes after a number.</summary>
    Postfix,

    /// <summary>ID: ideographs, and what breaks as they do.</summary>
    Ideographic,

    /// <summary>NS: characters that start no line.</summary>
    NonStarter,

    /// <summary>IN: leaders such as the ellipsis.</summary>
    Inseparable,

    /// <summary>GL: no break on either side.</summary>
    Glue,

    /// <summary>WJ: no break on either side, spaces or not.</summary>
    WordJoiner,

    /// <summary>ZW: a break may follow.</summary>
    ZeroWidthSpace,

    /// <summary>CM: marks, which belong to what is before them.</summary>
    CombiningMark,
}
