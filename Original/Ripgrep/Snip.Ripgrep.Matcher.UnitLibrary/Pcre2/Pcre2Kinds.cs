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

/// <summary>The verbs that change how a match is looked for.</summary>
internal enum Pcre2VerbKind
{
    /// <summary><c>(*MARK:name)</c>: a place that <c>(*SKIP:name)</c> can name.</summary>
    Mark,

    /// <summary><c>(*ACCEPT)</c>: the match, the call or the assertion succeeds here.</summary>
    Accept,

    /// <summary><c>(*COMMIT)</c>: going back to it, no match is looked for further on.</summary>
    Commit,

    /// <summary><c>(*PRUNE)</c>: going back to it, the match that starts here is given up.</summary>
    Prune,

    /// <summary><c>(*SKIP)</c>: going back to it, the next match is looked for from here.</summary>
    Skip,

    /// <summary><c>(*THEN)</c>: going back to it, the next alternative is tried.</summary>
    Then,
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
