using System.Collections.Immutable;
using System.Globalization;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace Snip.Composition.SideEffectAudit;

/// <summary>What a method tells its caller about <c>SideEffectGate</c>.</summary>
[Flags]
internal enum GateAnswer
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>It returns only when the gate allows; otherwise it throws.</summary>
    Throws = 1,

    /// <summary>What it returns is not null when the gate refuses.</summary>
    NotNullWhenRefused = 2,

    /// <summary>It returns true when the gate refuses.</summary>
    TrueWhenRefused = 4,

    /// <summary>It returns false when the gate refuses.</summary>
    FalseWhenRefused = 8,
}

/// <summary>What following a method's instructions found, supposing that nothing asked the gate before the method began.</summary>
/// <param name="Unasked">The sites that some way reaches without the gate having allowed it.</param>
/// <param name="UnaskedSideEffects">Those of them whose arguments, on such a way, make a side effect.</param>
/// <param name="SideEffects">The sites whose arguments make a side effect on any way.</param>
/// <param name="Answer">What the method tells its caller.</param>
internal sealed record GateFlowResult(HashSet<int> Unasked, HashSet<int> UnaskedSideEffects, HashSet<int> SideEffects, Dictionary<int, List<IlValue[]>> Arguments, GateAnswer Answer);

/// <summary>
/// Follows every way through a method's instructions and keeps, for each, whether <c>SideEffectGate</c> was asked and allowed it.
/// Only the way on which the gate's answer was looked at and was not a refusal counts as allowed.
/// </summary>
internal sealed class GateFlow
{
    private const int MostStatesPerInstruction = 100;

    private readonly ProgramMethod method;
    private readonly Func<CalledMethod, GateAnswer> answerOf;
    private readonly IReadOnlyList<IlValue> given;
    private readonly HashSet<long> changedParameters = [];
    private readonly Dictionary<int, int> indexByOffset = [];
    private readonly ImmutableArray<ExceptionRegion> regions;
    private readonly long? stateField;
    private readonly HashSet<long> unfollowedLocals = [];
    private readonly Dictionary<int, HashSet<string>> seen = [];
    private readonly Stack<(int Offset, State State)> pending = new();
    private readonly Dictionary<int, CallSite> siteByOffset;
    private readonly GateFlowResult found = new([], [], [], [], GateAnswer.None);
    private GateAnswer answer = GateAnswer.Throws | GateAnswer.NotNullWhenRefused | GateAnswer.TrueWhenRefused | GateAnswer.FalseWhenRefused;

    private GateFlow(ProgramMethod method, Func<CalledMethod, GateAnswer> answerOf, IReadOnlyList<IlValue> given)
    {
        this.given = given;
        this.method = method;
        this.answerOf = answerOf;
        regions = method.Assembly.ExceptionRegionsOf(method.Handle);
        siteByOffset = method.Sites.ToDictionary(site => site.Offset);
        for (int index = 0; index < method.Instructions.Count; index++)
        {
            IlInstruction instruction = method.Instructions[index];
            indexByOffset.Add(instruction.Offset, index);
            if ((LocalOf(instruction, "starg", "") ?? LocalOf(instruction, "ldarga", "")) is long changed)
            {
                _ = changedParameters.Add(changed);
            }

            if (instruction.Code.Value == OpCodes.Stfld.Value && IsOwnStateField(instruction) && method.Assembly.NameField((int)instruction.Operand) == "<>1__state")
            {
                stateField = -instruction.Operand;
            }

            if (LocalAddressed(instruction) is long addressed)
            {
                _ = unfollowedLocals.Add(addressed);
            }
            else if (LocalStored(instruction) is long stored && IsInFinally(instruction.Offset))
            {
                _ = unfollowedLocals.Add(stored); // a leave is followed to its target without the finally block
            }
        }
    }

    /// <summary>Follows a method.</summary>
    /// <param name="method">The method, which has a body.</param>
    /// <param name="answerOf">What a called method tells about the gate.</param>
    /// <param name="given">What is known of its arguments, without the object.</param>
    public static GateFlowResult Follow(ProgramMethod method, Func<CalledMethod, GateAnswer> answerOf, IReadOnlyList<IlValue> given) => new GateFlow(method, answerOf, given).Run();

    private GateFlowResult Run()
    {
        ImmutableDictionary<long, IlValue> locals = ImmutableDictionary<long, IlValue>.Empty;
        Enqueue(0, new State(false, [], stateField is long field ? locals.Add(field, new IlValue(IlValueKind.Constant, method.Assembly.FirstStateOf(method.Called.Type))) : locals));
        while (pending.TryPop(out (int Offset, State State) next))
        {
            Step(method.Instructions[indexByOffset[next.Offset]], next.State);
        }

        // An instruction no way reached is taken for an unasked one: a mistake here must not hide a call.
        foreach (CallSite site in method.Sites.Where(site => !seen.ContainsKey(site.Offset)))
        {
            _ = found.Unasked.Add(site.Offset);
            _ = SideEffectCatalogue.IsSideEffect(site.Method, []) && found.SideEffects.Add(site.Offset) && found.UnaskedSideEffects.Add(site.Offset);
        }

        return found with { Answer = answer };
    }

    private void Enqueue(int offset, State state)
    {
        if (!seen.TryGetValue(offset, out HashSet<string>? states))
        {
            seen.Add(offset, states = []);
        }

        if (states.Count >= MostStatesPerInstruction)
        {
            state = new State(state.IsAllowed, [.. state.Stack.Select(_ => IlValue.Unknown)], ImmutableDictionary<long, IlValue>.Empty);
        }

        if (!states.Add(state.Describe()))
        {
            return;
        }

        pending.Push((offset, state));
        foreach (ExceptionRegion region in regions.Where(region => offset >= region.TryOffset && offset < region.TryOffset + region.TryLength))
        {
            bool hasException = region.Kind is ExceptionRegionKind.Catch or ExceptionRegionKind.Filter;
            State caught = state with { Stack = hasException ? [IlValue.Unknown] : [] };
            Enqueue(region.HandlerOffset, caught);
            if (region.Kind == ExceptionRegionKind.Filter)
            {
                Enqueue(region.FilterOffset, caught);
            }
        }
    }

    private void Step(IlInstruction instruction, State state)
    {
        switch (instruction.Code.FlowControl)
        {
            case FlowControl.Return when instruction.Code.Value == OpCodes.Ret.Value:
                Return(state);
                break;
            case FlowControl.Return or FlowControl.Throw:
                break;
            case FlowControl.Branch:
                bool isLeave = instruction.Code.Value == OpCodes.Leave.Value || instruction.Code.Value == OpCodes.Leave_S.Value;
                Enqueue((int)instruction.Operand, isLeave ? state with { Stack = [] } : state);
                break;
            case FlowControl.Cond_Branch:
                Branch(instruction, state);
                break;
            case FlowControl.Call:
                Enqueue(instruction.Next, Call(instruction, state));
                break;
            default:
                Enqueue(instruction.Next, Compute(instruction, state));
                break;
        }
    }

    private void Return(State state)
    {
        if (state.IsAllowed)
        {
            return;
        }

        IlValue returned = method.Called.ReturnsValue ? state.Stack[^1] : IlValue.Unknown;
        answer &= returned.Kind switch
        {
            IlValueKind.Refusal or IlValueKind.NotNull => GateAnswer.NotNullWhenRefused,
            IlValueKind.TrueWhenRefused => GateAnswer.TrueWhenRefused,
            IlValueKind.FalseWhenRefused => GateAnswer.FalseWhenRefused,
            IlValueKind.Constant when method.Called.ReturnType == "System.Boolean" => returned.Number == 0 ? GateAnswer.FalseWhenRefused : GateAnswer.TrueWhenRefused,
            _ => GateAnswer.None,
        };
    }

    private void Branch(IlInstruction instruction, State state)
    {
        string name = instruction.Code.Name!;
        bool jumpsWhenTrue = name.StartsWith("brtrue", StringComparison.Ordinal);
        if (!jumpsWhenTrue && !name.StartsWith("brfalse", StringComparison.Ordinal))
        {
            BranchOnNumbers(instruction, state, name);
            return;
        }

        IlValue tested = state.Stack[^1];
        State popped = Pop(state, 1);
        State allowed = popped with { IsAllowed = true };
        (State? whenTrue, State? whenFalse) = tested.Kind switch
        {
            IlValueKind.Refusal or IlValueKind.TrueWhenRefused => (popped, allowed),
            IlValueKind.FalseWhenRefused => (allowed, popped),
            IlValueKind.NotNull => (popped, null),
            IlValueKind.Null => (null, popped),
            IlValueKind.Constant => tested.Number == 0 ? (null, popped) : (popped, null),
            _ => ((State?)popped, (State?)popped),
        };
        if ((jumpsWhenTrue ? whenTrue : whenFalse) is State jumps)
        {
            Enqueue((int)instruction.Operand, jumps);
        }

        if ((jumpsWhenTrue ? whenFalse : whenTrue) is State falls)
        {
            Enqueue(instruction.Next, falls);
        }
    }

    // A switch or a comparison: one way when the numbers are known, else every way.
    private void BranchOnNumbers(IlInstruction instruction, State state, string name)
    {
        bool isSwitch = name == "switch";
        State after = Pop(state, isSwitch ? 1 : 2);
        IlValue last = state.Stack[^1];
        if (isSwitch && last.Kind == IlValueKind.Constant)
        {
            Enqueue(last.Number >= 0 && last.Number < instruction.Targets.Length ? instruction.Targets[last.Number] : instruction.Next, after);
            return;
        }

        bool? jumps = !isSwitch && last.Kind == IlValueKind.Constant && state.Stack[^2].Kind == IlValueKind.Constant ? Compare(name, state.Stack[^2].Number, last.Number) : null;
        foreach (int target in isSwitch ? instruction.Targets : jumps == false ? [] : [(int)instruction.Operand])
        {
            Enqueue(target, after);
        }

        if (jumps != true)
        {
            Enqueue(instruction.Next, after);
        }
    }

    private static bool? Compare(string name, long left, long right) => (name.EndsWith(".s", StringComparison.Ordinal) ? name[..^2] : name) switch
    {
        "beq" => left == right,
        "bne.un" => left != right,
        "bge" => left >= right,
        "bgt" => left > right,
        "ble" => left <= right,
        "blt" => left < right,
        "bge.un" => (ulong)left >= (ulong)right,
        "bgt.un" => (ulong)left > (ulong)right,
        "ble.un" => (ulong)left <= (ulong)right,
        "blt.un" => (ulong)left < (ulong)right,
        _ => null,
    };

    private State Call(IlInstruction instruction, State state)
    {
        CallSite site = siteByOffset[instruction.Offset];
        if (site.Method == SideEffectCatalogue.FunctionPointer)
        {
            (int taken, bool returnsValue) = method.Assembly.DescribeIndirectCall((int)instruction.Operand);
            Note(site, [], state.IsAllowed);
            State called = Pop(state, taken);
            return returnsValue ? Push(called, IlValue.Unknown) : called;
        }

        int parameters = site.Method.Parameters.Length;
        IlValue[] arguments = [.. state.Stack.Skip(state.Stack.Length - parameters)];
        Note(site, arguments, state.IsAllowed);
        if (site.IsConstruction)
        {
            return Push(Pop(state, parameters), new IlValue(IlValueKind.NotNull));
        }

        GateAnswer told = answerOf(site.Method);
        State after = Pop(state, parameters + (site.Method.HasThis ? 1 : 0)) with { IsAllowed = state.IsAllowed || told.HasFlag(GateAnswer.Throws) };
        IlValueKind returned = told switch
        {
            _ when told.HasFlag(GateAnswer.NotNullWhenRefused) => IlValueKind.Refusal,
            _ when told.HasFlag(GateAnswer.TrueWhenRefused) => IlValueKind.TrueWhenRefused,
            _ when told.HasFlag(GateAnswer.FalseWhenRefused) => IlValueKind.FalseWhenRefused,
            _ => IlValueKind.Unknown,
        };
        return site.Method.ReturnsValue ? Push(after, new IlValue(returned)) : after;
    }

    private void Note(CallSite site, IlValue[] arguments, bool isAllowed)
    {
        bool isSideEffect = SideEffectCatalogue.IsSideEffect(site.Method, arguments);
        _ = isSideEffect && found.SideEffects.Add(site.Offset);
        _ = !isAllowed && found.Unasked.Add(site.Offset);
        _ = !isAllowed && isSideEffect && found.UnaskedSideEffects.Add(site.Offset);
        if (!isAllowed)
        {
            List<IlValue[]> known = found.Arguments.TryGetValue(site.Offset, out List<IlValue[]>? listed) ? listed : found.Arguments[site.Offset] = [];
            if (!known.Any(combination => combination.AsSpan().SequenceEqual(arguments)))
            {
                known.Add(arguments);
            }
        }
    }

    private State Compute(IlInstruction instruction, State state)
    {
        if (siteByOffset.TryGetValue(instruction.Offset, out CallSite? named))
        {
            Note(named, [], state.IsAllowed); // a delegate or a handle: what it will be given is not known
        }

        if (LocalStored(instruction) is long stored)
        {
            State popped = Pop(state, IsField(instruction) ? 2 : 1);
            State kept = unfollowedLocals.Contains(stored) ? popped : popped with { Locals = popped.Locals.SetItem(stored, state.Stack[^1]) };
            if (stored == stateField)
            {
                Resume(kept);
            }

            return kept;
        }

        if (LocalLoaded(instruction) is long loaded)
        {
            return Push(Pop(state, IsField(instruction) ? 1 : 0), state.Locals.GetValueOrDefault(loaded));
        }

        if (LocalOf(instruction, "ldarg", "") is long parameter)
        {
            return Push(state, GivenFor(parameter));
        }

        string name = instruction.Code.Name!;
        if (name == "dup")
        {
            return Push(state, state.Stack[^1]);
        }

        if (name is "isinst" or "castclass" || (name.StartsWith("conv.", StringComparison.Ordinal) && state.Stack[^1].Kind == IlValueKind.Constant))
        {
            // Only what is known to stay so: a refusal is a string, and "is string" keeps it.
            bool isKept = name.StartsWith("conv.", StringComparison.Ordinal) || state.Stack[^1].Kind is IlValueKind.Null
                || (state.Stack[^1].Kind == IlValueKind.Refusal && NamesString(instruction));
            return isKept ? state : Push(Pop(state, 1), IlValue.Unknown);
        }

        // A sum is only followed to a switch, which it moves to 0: a counter in a loop would have no end of values.
        if (name is "ceq" or "cgt.un" or "and" or "or" || (name is "add" or "sub" && IsBeforeSwitch(instruction)))
        {
            return Push(Pop(state, 2), Combine(name, state.Stack[^2], state.Stack[^1]));
        }

        State after = Pop(state, Taken(instruction.Code.StackBehaviourPop));
        return instruction.Code.StackBehaviourPush == StackBehaviour.Push0 ? after : Push(after, Loaded(instruction));
    }

    private IlValue GivenFor(long parameter)
    {
        long place = method.IsStatic ? parameter : parameter - 1;
        return changedParameters.Contains(parameter) || place < 0 || place >= given.Count ? IlValue.Unknown : given[(int)place];
    }

    // A state machine goes on later from the state it stores: with the answer the gate gave until then, and its fields, but not its local variables.
    private void Resume(State state) =>
        Enqueue(0, state with { Stack = [], Locals = state.Locals.RemoveRange(state.Locals.Keys.Where(local => local >= 0)) });

    private bool IsBeforeSwitch(IlInstruction instruction) => method.Instructions[indexByOffset[instruction.Next]].Code.Value == OpCodes.Switch.Value;

    private bool NamesString(IlInstruction instruction) => method.Assembly.NameType((int)instruction.Operand) == "System.String";

    private static IlValue Loaded(IlInstruction instruction)
    {
        string name = instruction.Code.Name!;
        return name switch
        {
            "ldnull" => new IlValue(IlValueKind.Null),
            "ldstr" => new IlValue(IlValueKind.NotNull),
            "ldc.i4.m1" => new IlValue(IlValueKind.Constant, -1),
            "ldc.i4" or "ldc.i4.s" or "ldc.i8" => new IlValue(IlValueKind.Constant, instruction.Operand),
            _ when name.StartsWith("ldc.i4.", StringComparison.Ordinal) => new IlValue(IlValueKind.Constant, name[^1] - '0'),
            _ => IlValue.Unknown,
        };
    }

    private static IlValue Combine(string name, IlValue left, IlValue right)
    {
        if (left.Kind == IlValueKind.Constant && right.Kind == IlValueKind.Constant)
        {
            return new IlValue(IlValueKind.Constant, name switch
            {
                "and" => left.Number & right.Number,
                "or" => left.Number | right.Number,
                "add" => left.Number + right.Number,
                "sub" => left.Number - right.Number,
                "ceq" => left.Number == right.Number ? 1 : 0,
                _ => (uint)left.Number > (uint)right.Number ? 1 : 0,
            });
        }

        bool isComparedWithZero = right.Kind == IlValueKind.Null || right.Is(0);
        if (!isComparedWithZero || name is not ("ceq" or "cgt.un"))
        {
            return IlValue.Unknown;
        }

        // ceq with null or false turns the answer around; cgt.un keeps it.
        bool isTurned = name == "ceq";
        return left.Kind switch
        {
            IlValueKind.Refusal or IlValueKind.TrueWhenRefused => new IlValue(isTurned ? IlValueKind.FalseWhenRefused : IlValueKind.TrueWhenRefused),
            IlValueKind.FalseWhenRefused => new IlValue(isTurned ? IlValueKind.TrueWhenRefused : IlValueKind.FalseWhenRefused),
            IlValueKind.NotNull => new IlValue(IlValueKind.Constant, isTurned ? 0 : 1),
            IlValueKind.Null => new IlValue(IlValueKind.Constant, isTurned ? 1 : 0),
            _ => IlValue.Unknown,
        };
    }

    private static int Taken(StackBehaviour behaviour) => behaviour switch
    {
        StackBehaviour.Pop0 => 0,
        StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1,
        StackBehaviour.Pop1_pop1 or StackBehaviour.Popi_pop1 or StackBehaviour.Popi_popi or StackBehaviour.Popi_popi8 or StackBehaviour.Popi_popr4
            or StackBehaviour.Popi_popr8 or StackBehaviour.Popref_pop1 or StackBehaviour.Popref_popi => 2,
        _ => 3,
    };

    private static State Pop(State state, int count) => state with { Stack = state.Stack.RemoveRange(state.Stack.Length - count, count) };

    private static State Push(State state, IlValue value) => state with { Stack = state.Stack.Add(value) };

    // A local variable's number; a state machine keeps its variables in its fields, told apart by a negative number.
    private long? LocalStored(IlInstruction instruction) => LocalOf(instruction, "stloc", "stfld");

    private long? LocalLoaded(IlInstruction instruction) => LocalOf(instruction, "ldloc", "ldfld");

    private long? LocalAddressed(IlInstruction instruction) => instruction.Code.Name!.StartsWith("ldloca", StringComparison.Ordinal) ? instruction.Operand : LocalOf(instruction, "ldloca", "ldflda");

    private long? LocalOf(IlInstruction instruction, string local, string field)
    {
        string name = instruction.Code.Name!;
        if (name == field)
        {
            return IsOwnStateField(instruction) ? -instruction.Operand : null;
        }

        return name == local || name == local + ".s" ? instruction.Operand
            : name.Length == local.Length + 2 && name.StartsWith(local + ".", StringComparison.Ordinal) ? name[^1] - '0'
            : null;
    }

    private static bool IsField(IlInstruction instruction) => instruction.Code.OperandType == OperandType.InlineField;

    private bool IsOwnStateField(IlInstruction instruction) =>
        method.Called.Name == "MoveNext" && method.Called.Type.Contains(">d", StringComparison.Ordinal)
        && MetadataTokens.EntityHandle((int)instruction.Operand).Kind == HandleKind.FieldDefinition
        && method.Assembly.DeclaresField(method.Called.Type, (int)instruction.Operand);

    private bool IsInFinally(int offset) => regions.Any(region =>
        region.Kind is ExceptionRegionKind.Finally or ExceptionRegionKind.Fault && offset >= region.HandlerOffset && offset < region.HandlerOffset + region.HandlerLength);

    private sealed record State(bool IsAllowed, ImmutableArray<IlValue> Stack, ImmutableDictionary<long, IlValue> Locals)
    {
        public string Describe()
        {
            IEnumerable<string> locals = Locals.Where(local => local.Value != IlValue.Unknown).OrderBy(local => local.Key)
                .Select(local => string.Create(CultureInfo.InvariantCulture, $"{local.Key}={local.Value.Kind}{local.Value.Number}"));
            return $"{IsAllowed}|{string.Join(',', Stack.Select(value => $"{value.Kind}{value.Number}"))}|{string.Join(',', locals)}";
        }
    }
}
