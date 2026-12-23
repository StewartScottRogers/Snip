namespace Snip.GoRegex;

/// <summary>Go's zero-width assertions (<c>regexp/syntax</c>'s <c>EmptyOp</c>).</summary>
internal enum GoRegexAssertion
{
    /// <summary><c>\A</c>, or <c>^</c> without <c>(?m)</c>.</summary>
    TextStart,

    /// <summary><c>\z</c>, or <c>$</c> without <c>(?m)</c>.</summary>
    TextEnd,

    /// <summary><c>(?m)^</c>.</summary>
    LineStart,

    /// <summary><c>(?m)$</c>.</summary>
    LineEnd,

    /// <summary><c>\b</c>, between an ASCII word character and anything else.</summary>
    WordBoundary,

    /// <summary><c>\B</c>.</summary>
    NoWordBoundary,
}
