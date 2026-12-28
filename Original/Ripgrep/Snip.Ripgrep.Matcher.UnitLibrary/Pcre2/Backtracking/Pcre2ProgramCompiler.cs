using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>Writes a pattern's parts as a <see cref="Pcre2Program"/>.</summary>
internal sealed class Pcre2ProgramCompiler
{
    /// <summary>The most instructions a program can have; more come only of huge counts of parts PCRE2 does not copy.</summary>
    private const int MostInstructions = 500_000;

    private readonly Pcre2Pattern pattern;
    private readonly string text;
    private readonly bool isUnicode;
    private readonly CharacterClass lineEnds;
    private readonly List<Pcre2Instruction> code = [];
    private readonly List<Pcre2CallInstruction> calls = [];
    private List<int> openGroups = [];
    private int alternatives = -1;
    private int alternativeCount;
    private int registerCount;

    private Pcre2ProgramCompiler(Pcre2Pattern pattern, string text, bool isUnicode)
    {
        this.pattern = pattern;
        this.text = text;
        this.isUnicode = isUnicode;
        registerCount = 3 * (pattern.GroupCount + 1);
        CharacterSet ends = isUnicode ? CharacterSet.Of((0xA, 0xD), (0x85, 0x85), (0x2028, 0x2029)) : CharacterSet.Of((0xA, 0xD));
        lineEnds = CharacterClass.Of(ends);
    }

    /// <summary>Writes a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="text">The pattern as typed, for a fault.</param>
    /// <param name="isUnicode">Whether the text is Unicode; false with <c>--no-unicode</c>.</param>
    /// <exception cref="RipgrepPatternException">The program would be too long.</exception>
    public static Pcre2Program Compile(Pcre2Pattern pattern, string text, bool isUnicode)
    {
        Pcre2ProgramCompiler compiler = new(pattern, text, isUnicode);
        compiler.Emit(pattern.Root);
        compiler.Add(new Pcre2MatchInstruction());
        compiler.EmitSubroutines();
        return new Pcre2Program(compiler.code, pattern.GroupCount, compiler.registerCount, pattern.GroupNumbers)
        {
            FirstBytes = compiler.HasCommit() ? Pcre2FirstBytes.Of(pattern.Root) : [],
        };
    }

    private bool HasCommit() => text.Contains("(*COMMIT", StringComparison.Ordinal);

    private T Add<T>(T instruction)
        where T : Pcre2Instruction
    {
        if (code.Count >= MostInstructions)
        {
            throw Pcre2Fault.Unsupported(text, text.Length, "a pattern that repeats this much").ToException();
        }

        code.Add(instruction);
        return instruction;
    }

    /// <summary>Writes each called group once, as what ends by leaving the call.</summary>
    private void EmitSubroutines()
    {
        Dictionary<int, int> starts = [];
        for (int index = 0; index < calls.Count; index++)
        {
            Pcre2CallInstruction call = calls[index];
            if (!starts.TryGetValue(call.Group, out int start))
            {
                start = code.Count;
                starts.Add(call.Group, start);
                openGroups = [];
                alternatives = -1;
                Emit(call.Group == 0 ? pattern.Root : pattern.Lengths.GroupOf(call.Group));
                Add(new Pcre2LeaveInstruction());
            }

            call.Target = start;
        }
    }

    private void Emit(Pcre2Node node)
    {
        switch (node)
        {
            case Pcre2Character character:
                Add(new Pcre2CharacterInstruction(character.Characters));
                break;
            case Pcre2Sequence sequence:
                foreach (Pcre2Node part in sequence.Parts)
                {
                    Emit(part);
                }

                break;
            case Pcre2Group group:
                EmitGroup(group);
                break;
            case Pcre2Repetition repetition:
                EmitRepetition(repetition);
                break;
            default:
                EmitOther(node);
                break;
        }
    }

    private void EmitOther(Pcre2Node node)
    {
        switch (node)
        {
            case Pcre2Position position:
                Add(new Pcre2PositionInstruction(position.Kind, position.Flags));
                break;
            case Pcre2Conditional conditional:
                EmitConditional(conditional);
                break;
            case Pcre2Verb verb:
                EmitVerb(verb);
                break;
            default:
                EmitShort(node);
                break;
        }
    }

    private void EmitShort(Pcre2Node node)
    {
        switch (node)
        {
            case Pcre2Call call:
                calls.Add(Add(new Pcre2CallInstruction(call.Group.Number)));
                break;
            case Pcre2LineBreak:
                Add(new Pcre2LineBreakInstruction(lineEnds));
                break;
            case Pcre2GraphemeCluster cluster:
                Add(new Pcre2GraphemeClusterInstruction(cluster.IsUnicode));
                break;
            default:
                Pcre2BackReference reference = (Pcre2BackReference)node;
                Add(new Pcre2BackReferenceInstruction(reference.Group.Numbers, reference.IgnoresCase, reference.IsCaselessRestricted, isUnicode));
                break;
        }
    }

    private void EmitVerb(Pcre2Verb verb)
    {
        if (verb.Kind == Pcre2VerbKind.Accept)
        {
            Add(new Pcre2AcceptInstruction([.. openGroups]));
            return;
        }

        Add(new Pcre2VerbInstruction(verb.Kind, verb.Name, alternatives));
    }

    private void EmitGroup(Pcre2Group group)
    {
        if (group.IsLookAround)
        {
            EmitLookAround(group);
        }
        else if (group.Kind == Pcre2GroupKind.Atomic)
        {
            EmitAtomic(() => EmitAlternatives(group.Branches, Emit));
        }
        else if (group.Number > 0)
        {
            EmitCapture(group);
        }
        else if (group.IsScriptRun)
        {
            EmitScriptRun(group);
        }
        else
        {
            EmitAlternatives(group.Branches, Emit);
        }
    }

    private void EmitScriptRun(Pcre2Group group)
    {
        int register = registerCount++;
        Add(new Pcre2MarkPlaceInstruction(register));
        EmitAlternatives(group.Branches, Emit);
        Add(new Pcre2ScriptRunInstruction(register));
    }

    private void EmitAtomic(Action inside)
    {
        Add(new Pcre2EnterInstruction(new Pcre2Scope { Kind = Pcre2ScopeKind.Atomic }));
        inside();
        Add(new Pcre2LeaveInstruction());
    }

    private void EmitCapture(Pcre2Group group)
    {
        Add(new Pcre2MarkPlaceInstruction((3 * group.Number) + 2));
        openGroups.Add(group.Number);
        EmitAlternatives(group.Branches, Emit);
        openGroups.RemoveAt(openGroups.Count - 1);
        Add(new Pcre2CaptureInstruction(group.Number));
    }

    private void EmitAlternatives(IReadOnlyList<Pcre2Node> branches, Action<Pcre2Node> emit)
    {
        if (branches.Count == 1)
        {
            emit(branches[0]);
            return;
        }

        int outer = alternatives;
        alternatives = alternativeCount++;
        List<Pcre2JumpInstruction> ends = [];
        for (int index = 0; index < branches.Count; index++)
        {
            Pcre2BranchInstruction branch = Add(new Pcre2BranchInstruction(alternatives));
            emit(branches[index]);
            if (index < branches.Count - 1)
            {
                ends.Add(Add(new Pcre2JumpInstruction()));
                branch.Next = code.Count;
            }
        }

        ends.ForEach(end => end.Target = code.Count);
        alternatives = outer;
    }

    private void EmitLookAround(Pcre2Group group)
    {
        bool isNegative = group.Kind is Pcre2GroupKind.NegativeLookAhead or Pcre2GroupKind.NegativeLookBehind;
        Pcre2EnterInstruction enter = EmitAssertion(group, isNegative, isCondition: false);
        int after = code.Count;
        enter.OnSuccess = isNegative ? -1 : after;
        enter.OnFailure = isNegative ? after : -1;
    }

    private Pcre2EnterInstruction EmitAssertion(Pcre2Group group, bool isNegative, bool isCondition)
    {
        Pcre2EnterInstruction enter = Add(new Pcre2EnterInstruction(new Pcre2Scope
        {
            Kind = group.IsNonAtomic ? Pcre2ScopeKind.NonAtomic : Pcre2ScopeKind.Assertion,
            IsBehind = group.IsLookBehind,
            EndsTextHere = group.IsLookBehind && group.Branches.Any(IsVaried),
            DiscardsCaptures = isNegative,
            ConfinesVerbs = isNegative || isCondition,
        }));
        List<int> outer = openGroups;
        openGroups = [];
        EmitAlternatives(group.Branches, group.IsLookBehind ? EmitBehind : Emit);
        openGroups = outer;
        Add(new Pcre2LeaveInstruction());
        return enter;
    }

    private bool IsVaried(Pcre2Node branch)
    {
        (long least, long? most) = pattern.Lengths.Of(branch);
        return least != most;
    }

    private void EmitBehind(Pcre2Node branch)
    {
        (long least, long? most) = pattern.Lengths.Of(branch);
        Add(new Pcre2BackStepInstruction((int)least, (int)most!.Value));
        Emit(branch);
    }

    private void EmitRepetition(Pcre2Repetition repetition)
    {
        if (repetition.Part is Pcre2Character character)
        {
            Add(new Pcre2CharacterRepeatInstruction(character.Characters, repetition.Least, repetition.Most ?? int.MaxValue, repetition.Kind));
        }
        else if (repetition.Part is Pcre2GraphemeCluster cluster)
        {
            Add(new Pcre2GraphemeClusterRepeatInstruction(cluster.IsUnicode, repetition.Least, repetition.Most ?? int.MaxValue, repetition.Kind));
        }
        else if (repetition.Kind == Pcre2RepetitionKind.Possessive)
        {
            EmitAtomic(() => EmitCopies(repetition, isLazy: false));
        }
        else
        {
            EmitCopies(repetition, repetition.Kind == Pcre2RepetitionKind.Lazy);
        }
    }

    /// <summary>Writes a repetition as PCRE2 does: copies that must match, then copies that may, or a loop.</summary>
    private void EmitCopies(Pcre2Repetition repetition, bool isLazy)
    {
        // A loop without an end matches its part at least once when the repetition does.
        int copies = repetition.Most is null ? Math.Max(0, repetition.Least - 1) : repetition.Least;
        for (int copy = 0; copy < copies; copy++)
        {
            Emit(repetition.Part);
        }

        if (repetition.Most is int most)
        {
            EmitOptional(repetition.Part, most - repetition.Least, isLazy);
        }
        else
        {
            EmitLoop(repetition.Part, repetition.Least == 0, isLazy);
        }
    }

    private void EmitOptional(Pcre2Node part, int times, bool isLazy)
    {
        List<Pcre2SplitInstruction> splits = [];
        for (int copy = 0; copy < times; copy++)
        {
            Pcre2SplitInstruction split = Add(new Pcre2SplitInstruction());
            split.First = code.Count;
            splits.Add(split);
            Emit(part);
        }

        splits.ForEach(split => Aim(split, code.Count, isLazy));
    }

    private void EmitLoop(Pcre2Node part, bool isOptional, bool isLazy)
    {
        Pcre2SplitInstruction? skip = isOptional ? Add(new Pcre2SplitInstruction()) : null;
        int start = code.Count;
        int register = registerCount++;
        Add(new Pcre2MarkPlaceInstruction(register));
        Emit(part);
        Add(new Pcre2LoopInstruction(register, start, isLazy));
        if (skip is not null)
        {
            skip.First = start;
            Aim(skip, code.Count, isLazy);
        }
    }

    // A split is written to try its part first; a lazy one tries what is after first.
    private static void Aim(Pcre2SplitInstruction split, int after, bool isLazy)
    {
        split.Second = isLazy ? split.First : after;
        split.First = isLazy ? after : split.First;
    }

    private void EmitConditional(Pcre2Conditional conditional)
    {
        if (conditional.IsDefinition)
        {
            return;
        }

        if (conditional.LookAround is Pcre2Group assertion)
        {
            EmitAssertionCondition(conditional, assertion);
            return;
        }

        Pcre2GroupReference group = conditional.Group!;
        int? called = group.TestsCall ? group.Number : group.Number > 0 ? null : group.RecursionNumber;
        Pcre2ConditionInstruction condition = Add(new Pcre2ConditionInstruction(group.Numbers, called));
        condition.Otherwise = EmitChoice(conditional.Branches);
    }

    private void EmitAssertionCondition(Pcre2Conditional conditional, Pcre2Group assertion)
    {
        bool isNegative = assertion.Kind is Pcre2GroupKind.NegativeLookAhead or Pcre2GroupKind.NegativeLookBehind;
        Pcre2EnterInstruction enter = EmitAssertion(assertion, isNegative, isCondition: true);
        int yes = code.Count;
        int no = EmitChoice(conditional.Branches);
        enter.OnSuccess = isNegative ? no : yes;
        enter.OnFailure = isNegative ? yes : no;
    }

    /// <summary>Writes the two parts of a condition.</summary>
    /// <returns>Where the part for a condition that does not hold starts.</returns>
    private int EmitChoice(IReadOnlyList<Pcre2Node> branches)
    {
        Emit(branches[0]);
        Pcre2JumpInstruction end = Add(new Pcre2JumpInstruction());
        int no = code.Count;
        foreach (Pcre2Node branch in branches.Skip(1))
        {
            Emit(branch);
        }

        end.Target = code.Count;
        return no;
    }
}
