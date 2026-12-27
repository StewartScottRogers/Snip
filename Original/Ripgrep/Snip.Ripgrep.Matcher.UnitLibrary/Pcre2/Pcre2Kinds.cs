namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>The places in a text that a pattern can name.</summary>
internal enum Pcre2PositionKind
{
    /// <summary><c>^</c>.</summary>
    Circumflex,

    /// <summary><c>$</c>.</summary>
    Dollar,

    /// <summary><c>\A</c>.</summary>
    TextStart,

    /// <summary><c>\Z</c>: the end of the text, or before a line end that is the last of it.</summary>
    TextEndOrLastLineEnd,

    /// <summary><c>\z</c>.</summary>
    TextEnd,

    /// <summary><c>\G</c>: where the search started.</summary>
    SearchStart,

    /// <summary><c>\b</c>.</summary>
    WordBoundary,

    /// <summary><c>\B</c>.</summary>
    NoWordBoundary,

    /// <summary><c>\K</c>: where the match found is said to start.</summary>
    MatchStart,

    /// <summary>None: <c>(*FAIL)</c>.</summary>
    Nowhere,
}

/// <summary>The kinds of groups.</summary>
internal enum Pcre2GroupKind
{
    /// <summary>A group that only holds alternatives, or captures too.</summary>
    Plain,

    /// <summary><c>(?&gt;...)</c>.</summary>
    Atomic,

    /// <summary><c>(?=...)</c>.</summary>
    LookAhead,

    /// <summary><c>(?!...)</c>.</summary>
    NegativeLookAhead,

    /// <summary><c>(?&lt;=...)</c>.</summary>
    LookBehind,

    /// <summary><c>(?&lt;!...)</c>.</summary>
    NegativeLookBehind,
}

/// <summary>How many times a repetition tries first.</summary>
internal enum Pcre2RepetitionKind
{
    /// <summary>As many as it can.</summary>
    Greedy,

    /// <summary>As few as it can.</summary>
    Lazy,

    /// <summary>As many as it can, and never fewer.</summary>
    Possessive,
}
