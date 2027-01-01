namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>What a frame holds, which says what going back to it does.</summary>
internal enum Pcre2FrameKind
{
    /// <summary>Another way on: an instruction and a place in the text.</summary>
    Choice,

    /// <summary>What a register held before.</summary>
    Register,

    /// <summary>Where the match was said to start before.</summary>
    MatchStart,

    /// <summary>What was entered before.</summary>
    Scope,

    /// <summary>Where a group, a call or an assertion was entered.</summary>
    Barrier,

    /// <summary>A character repeated greedily that can give back characters.</summary>
    GiveBack,

    /// <summary>A character repeated lazily that can take more.</summary>
    TakeMore,

    /// <summary>A look-behind that can start further on.</summary>
    BackStep,

    /// <summary>A group of alternatives, with the next one when there is one.</summary>
    Branch,

    /// <summary>A verb, which changes how matching goes on once it is gone back to.</summary>
    Verb,

    /// <summary>A mark that <c>(*SKIP:name)</c> can name.</summary>
    Mark,
}

/// <summary>Where a verb was passed, and what follows its colon.</summary>
/// <param name="Call">The call it was passed in; null outside every call.</param>
/// <param name="Name">What follows its colon.</param>
internal sealed record Pcre2VerbSite(Pcre2Scope? Call, string Name);

/// <summary>One thing to do when a match has to go back.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Target">An instruction, a register or a kind of verb.</param>
/// <param name="Position">A place in the text, or what a register held.</param>
/// <param name="Value">A limit, a count or the number of a group of alternatives.</param>
/// <param name="Data">What else the kind needs.</param>
internal readonly record struct Pcre2Frame(Pcre2FrameKind Kind, int Target, int Position, int Value = 0, object? Data = null);
