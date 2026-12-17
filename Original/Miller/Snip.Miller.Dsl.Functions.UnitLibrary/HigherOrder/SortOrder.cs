namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>The orders <c>sort</c>'s flag string picks from.</summary>
internal enum SortOrder
{
    /// <summary>Miller's ordering across types (<c>n</c>); map keys by their float value where both parse.</summary>
    Numerical,

    /// <summary>By the values' text, byte by byte (<c>f</c>).</summary>
    Lexical,

    /// <summary>By the values' lower-cased text (<c>c</c>).</summary>
    CaseFold,

    /// <summary>natsort's natural order (<c>t</c>).</summary>
    Natural,
}
