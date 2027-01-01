namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>How the machine enters and leaves groups, calls and assertions.</summary>
internal sealed partial class Pcre2Machine
{
    /// <summary>Enters a group, call or assertion here.</summary>
    /// <param name="entered">What is entered, without where.</param>
    public void Enter(Pcre2Scope entered)
    {
        Scope = entered with
        {
            Parent = Scope,
            Height = frames.Count,
            Position = Position,
            End = entered.EndsTextHere ? Position : End,
            Caller = Scope?.Call,
            Depth = (Scope?.Depth ?? 0) + (entered.Kind == Pcre2ScopeKind.Call ? 1 : 0),
        };
        Push(new Pcre2Frame(Pcre2FrameKind.Barrier, 0, Position, 0, Scope));
    }

    /// <summary>Enters a call, which gives the registers back as they are when it returns.</summary>
    /// <param name="group">The group called; 0 for the whole pattern.</param>
    /// <exception cref="PatternSearchException">The calls inside one another hold too much.</exception>
    public void Call(int group)
    {
        if (((Scope?.Depth ?? 0) + 1L) * registers.Length > MostSavedRegisters)
        {
            throw new PatternSearchException(StackLimit, null);
        }

        Spend(registers.Length);
        Enter(new Pcre2Scope { Kind = Pcre2ScopeKind.Call, Group = group, Registers = [.. registers], OnSuccess = Next, ConfinesVerbs = true });
    }

    /// <summary>Leaves what was entered last, at its end.</summary>
    /// <returns>Whether matching can go on.</returns>
    public bool Leave()
    {
        Pcre2Scope left = Scope!;
        if (left.IsBehind && Position != left.Position)
        {
            return false;
        }

        return left.Kind switch
        {
            Pcre2ScopeKind.Atomic => LeaveAtomic(left),
            Pcre2ScopeKind.Call => Return(left),
            Pcre2ScopeKind.Assertion => LeaveAssertion(left),
            _ => LeaveNonAtomic(left),
        };
    }

    private bool LeaveAtomic(Pcre2Scope left)
    {
        Cut(left, discardsCaptures: false);
        return true;
    }

    private bool Return(Pcre2Scope left)
    {
        for (int register = 0; register < registers.Length; register++)
        {
            if (registers[register] != left.Registers[register])
            {
                Set(register, left.Registers[register]);
            }
        }

        SetScope(left.Parent);
        Next = left.OnSuccess;
        return true;
    }

    private bool LeaveNonAtomic(Pcre2Scope left)
    {
        SetScope(left.Parent);
        (Position, Next) = (left.Position, left.OnSuccess);
        return true;
    }

    private bool LeaveAssertion(Pcre2Scope left)
    {
        Cut(left, left.DiscardsCaptures);
        Position = left.Position;
        Next = left.OnSuccess;
        return left.OnSuccess >= 0;
    }

    // Changes what is entered, so that going back changes it back.
    private void SetScope(Pcre2Scope? scope)
    {
        Push(new Pcre2Frame(Pcre2FrameKind.Scope, 0, 0, 0, Scope));
        Scope = scope;
    }

    /// <summary>Forgets every way back into what was entered, but for what undoes its captures.</summary>
    private void Cut(Pcre2Scope left, bool discardsCaptures)
    {
        Spend(frames.Count - left.Height);
        if (discardsCaptures)
        {
            UndoAll(left.Height);
        }
        else
        {
            KeepUndoing(left.Height);
        }

        Scope = left.Parent;
    }

    private void UndoAll(int height)
    {
        while (frames.Count > height)
        {
            Undo(Pop());
        }
    }

    private void KeepUndoing(int height)
    {
        int kept = height;
        for (int index = height; index < frames.Count; index++)
        {
            if (frames[index].Kind is Pcre2FrameKind.Register or Pcre2FrameKind.MatchStart)
            {
                frames[kept++] = frames[index];
            }
        }

        frames.RemoveRange(kept, frames.Count - kept);
    }

    /// <summary><c>(*ACCEPT)</c>: the call or assertion it is in succeeds, or else the match does.</summary>
    /// <returns>Whether matching can go on.</returns>
    public bool Accept()
    {
        Pcre2Scope? target = Scope;
        while (target is { Kind: Pcre2ScopeKind.Atomic })
        {
            target = target.Parent;
        }

        if (target is null)
        {
            IsMatched = true;
            return true;
        }

        SetScope(target);
        return Leave();
    }

    /// <summary>Goes back to where an alternative of a look-behind can start.</summary>
    /// <param name="least">The least number of characters it matches.</param>
    /// <param name="most">The greatest.</param>
    /// <returns>Whether there is text enough before.</returns>
    public bool StepBack(int least, int most)
    {
        int count = 0;
        Position = Scope!.Position;
        while (count < most && Position > TextStart)
        {
            Position = Previous(Position);
            count++;
        }

        Spend(count);
        if (count < least)
        {
            return false;
        }

        if (count > least)
        {
            PushBackStep(Position, count - least);
        }

        return true;
    }

    private void PushBackStep(int start, int left)
    {
        CodePointAt(start, out int length);
        Push(new Pcre2Frame(Pcre2FrameKind.BackStep, Next, start + length, left - 1));
    }
}
