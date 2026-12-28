namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>How the machine goes back.</summary>
internal sealed partial class Pcre2Machine
{
    /// <summary>Goes back to the last thing remembered that gives another way on.</summary>
    /// <returns>Whether there is one.</returns>
    private bool GoBack()
    {
        while (frames.Count > 0)
        {
            Spend(1);
            if (Resume(Pop()))
            {
                return true;
            }
        }

        return false;
    }

    private Pcre2Frame Pop()
    {
        Pcre2Frame frame = frames[^1];
        frames.RemoveAt(frames.Count - 1);
        return frame;
    }

    private bool Resume(Pcre2Frame frame) => frame.Kind switch
    {
        Pcre2FrameKind.Choice => GoOn(frame.Target, frame.Position),
        Pcre2FrameKind.Branch => frame.Target >= 0 && GoOn(frame.Target, frame.Position),
        Pcre2FrameKind.Barrier => Abandon((Pcre2Scope)frame.Data!),
        _ => ResumeOther(frame),
    };

    private bool ResumeOther(Pcre2Frame frame) => frame.Kind switch
    {
        Pcre2FrameKind.Verb => Unwind(frame),
        Pcre2FrameKind.GiveBack => GiveBack(frame),
        Pcre2FrameKind.TakeMore => TakeMore(frame),
        Pcre2FrameKind.BackStep => StartFurtherOn(frame),
        _ => Undo(frame),
    };

    private bool GoOn(int instruction, int position)
    {
        (Next, Position) = (instruction, position);
        return true;
    }

    /// <summary>Sets back what a frame remembers, which gives no way on.</summary>
    /// <returns>False.</returns>
    private bool Undo(Pcre2Frame frame)
    {
        switch (frame.Kind)
        {
            case Pcre2FrameKind.Register:
                registers[frame.Target] = frame.Position;
                break;
            case Pcre2FrameKind.MatchStart:
                matchStart = frame.Position;
                break;
            case Pcre2FrameKind.Scope:
                Scope = (Pcre2Scope?)frame.Data;
                break;
        }

        return false;
    }

    /// <summary>Gives up a group, call or assertion in which nothing more matches.</summary>
    private bool Abandon(Pcre2Scope abandoned)
    {
        Scope = abandoned.Parent;
        return abandoned.OnFailure >= 0 && GoOn(abandoned.OnFailure, abandoned.Position);
    }

    private bool GiveBack(Pcre2Frame frame)
    {
        int position = ((Pcre2RepeatInstruction)frame.Data!).Before(this, frame.Position, frame.Value);
        if (position > frame.Value)
        {
            Push(frame with { Position = position });
        }

        return GoOn(frame.Target, position);
    }

    private bool TakeMore(Pcre2Frame frame)
    {
        Pcre2RepeatInstruction repeated = (Pcre2RepeatInstruction)frame.Data!;
        Position = frame.Position;
        if (!repeated.TakeOne(this))
        {
            return false;
        }

        if (frame.Value + 1 < repeated.Most)
        {
            Push(frame with { Position = Position, Value = frame.Value + 1 });
        }

        return GoOn(frame.Target, Position);
    }

    private bool StartFurtherOn(Pcre2Frame frame)
    {
        if (frame.Value > 0)
        {
            CodePointAt(frame.Position, out int length);
            Push(frame with { Position = frame.Position + length, Value = frame.Value - 1 });
        }

        return GoOn(frame.Target, frame.Position);
    }
}
