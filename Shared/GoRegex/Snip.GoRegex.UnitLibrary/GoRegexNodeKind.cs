namespace Snip.GoRegex;

/// <summary>What a <see cref="GoRegexNode"/> matches.</summary>
internal enum GoRegexNodeKind
{
    /// <summary>The empty string.</summary>
    Empty,

    /// <summary>One code point of a set.</summary>
    Class,

    /// <summary>A place in the text, such as its start.</summary>
    Assertion,

    /// <summary>A numbered group around its one child.</summary>
    Capture,

    /// <summary>Its children, one after another.</summary>
    Concatenation,

    /// <summary>Any one of its children, the first that leads to a match.</summary>
    Alternation,

    /// <summary>Its one child, repeated.</summary>
    Repetition,
}
