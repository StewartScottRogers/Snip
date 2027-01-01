namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>What going back to a verb does.</summary>
internal sealed partial class Pcre2Machine
{
    /// <summary>Goes back past every way on, up to what stops the verb.</summary>
    /// <returns>Whether there is a way on; a <c>(*SKIP:name)</c> without its mark changes nothing.</returns>
    private bool Unwind(Pcre2Frame verb)
    {
        Pcre2VerbKind kind = (Pcre2VerbKind)verb.Target;
        Pcre2VerbSite site = (Pcre2VerbSite)verb.Data!;
        if (SkipTarget(kind, site, verb.Position) is not int skipTo)
        {
            return false;
        }

        while (frames.Count > 0)
        {
            Spend(1);
            Pcre2Frame frame = Pop();
            if (Stops(frame, kind, verb.Value, site))
            {
                // A confining scope is given up; an alternative of (*THEN) is gone on with.
                return Resume(frame);
            }

            Pass(frame);
        }

        GiveUpPlace(kind, skipTo);
        return false;
    }

    // Where (*SKIP) goes on; null for a (*SKIP:name) without its mark. Other verbs do not ask.
    private int? SkipTarget(Pcre2VerbKind kind, Pcre2VerbSite site, int passed) =>
        kind == Pcre2VerbKind.Skip && site.Name.Length > 0 ? FindMark(site.Name) : passed;

    private static bool Stops(Pcre2Frame frame, Pcre2VerbKind kind, int alternatives, Pcre2VerbSite site) =>
        (frame.Kind == Pcre2FrameKind.Barrier && Confines((Pcre2Scope)frame.Data!, site))
        || (kind == Pcre2VerbKind.Then && IsAlternativeOf(frame, alternatives, site));

    private void GiveUpPlace(Pcre2VerbKind kind, int skipTo)
    {
        SkipTo = skipTo;
        Outcome = kind switch
        {
            Pcre2VerbKind.Commit => Pcre2Outcome.Stop,
            Pcre2VerbKind.Skip => Pcre2Outcome.Skip,
            _ => Pcre2Outcome.NextPlace,
        };
    }

    // A call that has returned confines the verbs passed in it, not those passed after it.
    private static bool Confines(Pcre2Scope entered, Pcre2VerbSite site)
    {
        if (entered.Kind != Pcre2ScopeKind.Call)
        {
            return entered.ConfinesVerbs;
        }

        Pcre2Scope? call = site.Call;
        while (call is not null && !ReferenceEquals(call, entered))
        {
            call = call.Caller;
        }

        return call is not null;
    }

    // Whether a frame is of the alternatives the verb is in, in the same call.
    private static bool IsAlternativeOf(Pcre2Frame frame, int alternatives, Pcre2VerbSite site) =>
        frame.Kind == Pcre2FrameKind.Branch && frame.Value == alternatives && ReferenceEquals(frame.Data, site.Call);

    private void Pass(Pcre2Frame frame)
    {
        if (frame.Kind == Pcre2FrameKind.Barrier)
        {
            Scope = ((Pcre2Scope)frame.Data!).Parent;
        }
        else
        {
            Undo(frame);
        }
    }

    private int? FindMark(string name)
    {
        for (int index = frames.Count - 1; index >= 0; index--)
        {
            Spend(1);
            if (frames[index].Kind == Pcre2FrameKind.Mark && name.Equals(frames[index].Data))
            {
                return frames[index].Position;
            }
        }

        return null;
    }
}
