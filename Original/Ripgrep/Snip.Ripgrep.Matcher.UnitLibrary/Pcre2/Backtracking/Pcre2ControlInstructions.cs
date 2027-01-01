namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>Goes on elsewhere.</summary>
internal sealed class Pcre2JumpInstruction : Pcre2Instruction
{
    /// <summary>Where.</summary>
    public int Target { get; set; }

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Next = Target;
        return true;
    }
}

/// <summary>Tries one of two ways, and the other when that fails.</summary>
internal sealed class Pcre2SplitInstruction : Pcre2Instruction
{
    /// <summary>What is tried first.</summary>
    public int First { get; set; }

    /// <summary>What is tried next.</summary>
    public int Second { get; set; }

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Push(new Pcre2Frame(Pcre2FrameKind.Choice, Second, machine.Position));
        machine.Next = First;
        return true;
    }
}

/// <summary>Stands before each alternative of a group of several.</summary>
/// <param name="group">The group's number among the groups of alternatives, which <c>(*THEN)</c> names it by.</param>
internal sealed class Pcre2BranchInstruction(int group) : Pcre2Instruction
{
    /// <summary>Where the next alternative is; -1 at the last one.</summary>
    public int Next { get; set; } = -1;

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Push(new Pcre2Frame(Pcre2FrameKind.Branch, Next, machine.Position, group, machine.Scope?.Call));
        return true;
    }
}

/// <summary>Sets a register to the place in the text: where a group or a turn of a loop starts.</summary>
/// <param name="register">The register.</param>
internal sealed class Pcre2MarkPlaceInstruction(int register) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Set(register, machine.Position);
        return true;
    }
}

/// <summary>Ends a group that captures.</summary>
/// <param name="group">Its number.</param>
internal sealed class Pcre2CaptureInstruction(int group) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Capture(group);
        return true;
    }
}

/// <summary>Ends a turn of a loop without a greatest number of turns. A turn that matched no text is the last one.</summary>
/// <param name="register">Where the turn started.</param>
/// <param name="start">Where a turn starts.</param>
/// <param name="isLazy">Whether no more turn is tried first.</param>
internal sealed class Pcre2LoopInstruction(int register, int start, bool isLazy) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        if (machine.Position == machine.Register(register))
        {
            return true;
        }

        machine.Push(new Pcre2Frame(Pcre2FrameKind.Choice, isLazy ? start : machine.Next, machine.Position));
        machine.Next = isLazy ? machine.Next : start;
        return true;
    }
}

/// <summary>Enters a group, call or assertion, as <paramref name="entered"/> says.</summary>
/// <param name="entered">What is entered, without where.</param>
internal sealed class Pcre2EnterInstruction(Pcre2Scope entered) : Pcre2Instruction
{
    /// <summary>The instruction to go on at when its end is reached.</summary>
    public int OnSuccess { get; set; } = -1;

    /// <summary>The instruction to go on at when nothing in it matches.</summary>
    public int OnFailure { get; set; } = -1;

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Enter(entered with { OnSuccess = OnSuccess, OnFailure = OnFailure });
        return true;
    }
}

/// <summary>The end of what was entered last, and of a called group.</summary>
internal sealed class Pcre2LeaveInstruction : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine) => machine.Leave();
}

/// <summary>Goes back in the text at the start of an alternative of a look-behind, by the greatest number of characters first.</summary>
/// <param name="least">The least number of characters the alternative matches.</param>
/// <param name="most">The greatest.</param>
internal sealed class Pcre2BackStepInstruction(int least, int most) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine) => machine.StepBack(least, most);
}

/// <summary>Calls a group, or the whole pattern.</summary>
/// <param name="group">The group's number; 0 for the whole pattern.</param>
internal sealed class Pcre2CallInstruction(int group) : Pcre2Instruction
{
    /// <summary>Where the group's subroutine starts, set once it is written.</summary>
    public int Target { get; set; }

    /// <summary>The group's number.</summary>
    public int Group { get; } = group;

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Call(Group);
        machine.Next = Target;
        return true;
    }
}

/// <summary>A verb, or a mark that one can name.</summary>
/// <param name="kind">Which.</param>
/// <param name="name">What follows its colon.</param>
/// <param name="alternatives">For <c>(*THEN)</c>, the number of the innermost group of several alternatives around it; -1 when there is none.</param>
internal sealed class Pcre2VerbInstruction(Pcre2VerbKind kind, string name, int alternatives) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Push(kind == Pcre2VerbKind.Mark
            ? new Pcre2Frame(Pcre2FrameKind.Mark, 0, machine.Position, 0, name)
            : new Pcre2Frame(Pcre2FrameKind.Verb, (int)kind, machine.Position, alternatives, new Pcre2VerbSite(machine.Scope?.Call, name)));
        return true;
    }
}

/// <summary><c>(*ACCEPT)</c>: ends the groups around it, and then the call, the assertion or the match.</summary>
/// <param name="groups">The groups that capture around it, up to the assertion it is in.</param>
internal sealed class Pcre2AcceptInstruction(IReadOnlyList<int> groups) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        foreach (int group in groups)
        {
            machine.Capture(group);
        }

        return machine.Accept();
    }
}

/// <summary>Goes elsewhere unless a condition holds: that a group captured, or that the pattern is in a call.</summary>
/// <param name="groups">The groups of which one must have captured, or, for <c>(?(R&amp;name)...)</c>, one must be called.</param>
/// <param name="called">The group a call must be of, 0 for the whole pattern, -1 for any call; null when the condition is about a capture.</param>
internal sealed class Pcre2ConditionInstruction(IReadOnlyList<int> groups, int? called) : Pcre2Instruction
{
    /// <summary>Where the part for a condition that does not hold is.</summary>
    public int Otherwise { get; set; }

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.Next = Holds(machine) ? machine.Next : Otherwise;
        return true;
    }

    private bool Holds(Pcre2Machine machine)
    {
        return called is int wanted ? IsCalled(machine.Scope?.Call, wanted) : machine.FirstCaptured(groups) is not null;
    }

    private bool IsCalled(Pcre2Scope? call, int wanted) => call is not null && (wanted < 0 || call.Group == wanted || groups.Contains(call.Group));
}

/// <summary>Ends <c>(*script_run:...)</c>: goes back when what it matched is no script run.</summary>
/// <param name="register">Where it started.</param>
internal sealed class Pcre2ScriptRunInstruction(int register) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine) => machine.IsScriptRunSince(machine.Register(register));
}

/// <summary>The end of the pattern.</summary>
internal sealed class Pcre2MatchInstruction : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        machine.IsMatched = true;
        return true;
    }
}
