namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>What has been entered and is not yet left.</summary>
internal enum Pcre2ScopeKind
{
    /// <summary><c>(?&gt;...)</c>: once left, it is not gone back into.</summary>
    Atomic,

    /// <summary>A call of a group, after which the groups hold what they held before.</summary>
    Call,

    /// <summary>A look-around, or the assertion of a condition: once left, it is not gone back into.</summary>
    Assertion,

    /// <summary>A look-around that can be gone back into.</summary>
    NonAtomic,
}

/// <summary>A group, call or assertion that was entered.</summary>
internal sealed record Pcre2Scope
{
    /// <summary>What it is.</summary>
    public required Pcre2ScopeKind Kind { get; init; }

    /// <summary>What was entered before it and is not left.</summary>
    public Pcre2Scope? Parent { get; init; }

    /// <summary>How many frames there were when it was entered.</summary>
    public int Height { get; init; }

    /// <summary>Where in the text it was entered.</summary>
    public int Position { get; init; }

    /// <summary>Where the text ends in it; a look-behind of several lengths ends it where it stands.</summary>
    public int End { get; init; }

    /// <summary>The instruction to go on at when its end is reached; -1 when reaching it fails, as in <c>(?!...)</c>.</summary>
    public int OnSuccess { get; init; }

    /// <summary>The instruction to go on at when nothing in it matches; -1 when matching then goes back further.</summary>
    public int OnFailure { get; init; } = -1;

    /// <summary>Whether it looks at the text before it, and so has to end where it stands.</summary>
    public bool IsBehind { get; init; }

    /// <summary>
    /// Whether the text ends where it is entered: a look-behind with an alternative of several lengths, for which rg's PCRE2 takes the place the
    /// look-behind stands at for the end of the text.
    /// </summary>
    public bool EndsTextHere { get; init; }

    /// <summary>Whether what its groups captured is forgotten when its end is reached.</summary>
    public bool DiscardsCaptures { get; init; }

    /// <summary>Whether a verb gone back to in it ends it only, not the match, as in a call, a negative look-around or a condition.</summary>
    public bool ConfinesVerbs { get; init; }

    /// <summary>The group a call is of; 0 for the whole pattern.</summary>
    public int Group { get; init; }

    /// <summary>What the registers held when a call was made.</summary>
    public int[] Registers { get; init; } = [];

    /// <summary>The call it is in; null outside every call.</summary>
    public Pcre2Scope? Caller { get; init; }

    /// <summary>The number of calls it is in, with itself when it is one.</summary>
    public int Depth { get; init; }

    /// <summary>The call a verb or an alternative in it belongs to: itself when it is one.</summary>
    public Pcre2Scope? Call => Kind == Pcre2ScopeKind.Call ? this : Caller;
}
