using System.Runtime.CompilerServices;

namespace Snip.GoRegex;

/// <summary>Turns a parsed pattern into a program, as Go's <c>regexp/syntax</c> <c>Compile</c> does, so the choices are tried in Go's order.</summary>
internal sealed class GoRegexCompiler
{
    private const int FailStep = 0;

    private readonly List<GoRegexInstruction> _instructions = [new(GoRegexOperation.Fail, FailStep, 0, GoRegexRuneSet.Empty)];

    private GoRegexCompiler()
    {
    }

    /// <summary>Compiles a pattern.</summary>
    /// <param name="pattern">The parsed pattern.</param>
    /// <param name="groupCount">How many groups it captures, the whole match included.</param>
    /// <returns>The program.</returns>
    public static GoRegexProgram Compile(GoRegexNode pattern, int groupCount)
    {
        GoRegexCompiler compiler = new();
        Fragment whole = compiler.Compile(pattern);
        compiler.Patch(whole.Exits, compiler.Add(GoRegexOperation.Match));
        return new([.. compiler._instructions], whole.Start, groupCount);
    }

    // A pattern may nest 1000 deep, so a caller with little stack left gets a new one.
    private Fragment Compile(GoRegexNode node) =>
        RuntimeHelpers.TryEnsureSufficientExecutionStack()
            ? CompileHere(node)
            : Task.Factory.StartNew(() => CompileHere(node), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).GetAwaiter().GetResult();

    private Fragment CompileHere(GoRegexNode node)
    {
        GoRegexNode simple = node.Simplify();
        return simple.Kind switch
        {
            GoRegexNodeKind.Class => Step(GoRegexOperation.Take, 0, simple.Set) with { MatchesEmpty = false },
            GoRegexNodeKind.Assertion => Step(GoRegexOperation.Assert, (int)simple.Assertion, GoRegexRuneSet.Empty),
            GoRegexNodeKind.Capture => Capture(simple),
            GoRegexNodeKind.Concatenation => Fold(simple.Children, Follow),
            GoRegexNodeKind.Alternation => Fold(simple.Children, Choose),
            GoRegexNodeKind.Repetition => Repeat(simple),
            _ => Step(GoRegexOperation.Nothing, 0, GoRegexRuneSet.Empty),
        };
    }

    private Fragment Fold(IReadOnlyList<GoRegexNode> children, Func<Fragment, Fragment, Fragment> join)
    {
        Fragment joined = Compile(children[0]);
        for (int index = 1; index < children.Count; index++)
        {
            joined = join(joined, Compile(children[index]));
        }

        return joined;
    }

    private Fragment Capture(GoRegexNode node)
    {
        Fragment open = Step(GoRegexOperation.Capture, 2 * node.CaptureNumber, GoRegexRuneSet.Empty);
        Fragment held = Compile(node.Children[0]);
        return Follow(Follow(open, held), Step(GoRegexOperation.Capture, (2 * node.CaptureNumber) + 1, GoRegexRuneSet.Empty));
    }

    // x{2,} is xx+, and x{2,4} is xx(?:x(?:x)?)?.
    private Fragment Repeat(GoRegexNode node)
    {
        GoRegexNode child = node.Children[0];
        if (node.Maximum == GoRegexNode.Unbounded)
        {
            Fragment last = node.Minimum == 0 ? Star(Compile(child), node.Greedy) : Plus(Compile(child), node.Greedy);
            return Copies(child, node.Minimum - 1, last);
        }

        if (node.Minimum == node.Maximum)
        {
            return Copies(child, node.Minimum - 1, Compile(child));
        }

        Fragment optional = Optional(Compile(child), node.Greedy);
        for (int copy = node.Minimum + 1; copy < node.Maximum; copy++)
        {
            optional = Optional(Follow(Compile(child), optional), node.Greedy);
        }

        return Copies(child, node.Minimum, optional);
    }

    private Fragment Copies(GoRegexNode child, int count, Fragment last)
    {
        for (int copy = 0; copy < count; copy++)
        {
            last = Follow(Compile(child), last);
        }

        return last;
    }

    private Fragment Follow(Fragment first, Fragment second)
    {
        Patch(first.Exits, second.Start);
        return new(first.Start, second.Exits, first.MatchesEmpty && second.MatchesEmpty);
    }

    private Fragment Choose(Fragment first, Fragment second) =>
        new(Add(GoRegexOperation.Choose, first.Start, second.Start), Join(first.Exits, second.Exits), first.MatchesEmpty || second.MatchesEmpty);

    // Go runs x* as (?:x+)? when x can match nothing, to keep the order of the choices right (golang.org/issue/46123).
    private Fragment Star(Fragment repeated, bool greedy)
    {
        return repeated.MatchesEmpty ? Optional(Plus(repeated, greedy), greedy) : Loop(repeated, greedy);
    }

    private Fragment Plus(Fragment repeated, bool greedy) => Loop(repeated, greedy) with { Start = repeated.Start, MatchesEmpty = repeated.MatchesEmpty };

    private Fragment Loop(Fragment repeated, bool greedy)
    {
        (int choice, ExitList exits) = Fork(repeated.Start, greedy);
        Patch(repeated.Exits, choice);
        return new(choice, exits, MatchesEmpty: true);
    }

    private Fragment Optional(Fragment optional, bool greedy)
    {
        (int choice, ExitList exits) = Fork(optional.Start, greedy);
        return new(choice, Join(exits, optional.Exits), MatchesEmpty: true);
    }

    private (int Choice, ExitList Exits) Fork(int inside, bool greedy)
    {
        int choice = greedy ? Add(GoRegexOperation.Choose, inside, FailStep) : Add(GoRegexOperation.Choose, FailStep, inside);
        int exit = (choice << 1) | (greedy ? 1 : 0);
        return (choice, new(exit, exit));
    }

    private Fragment Step(GoRegexOperation operation, int argument, GoRegexRuneSet set)
    {
        int step = Add(operation, FailStep, argument, set);
        return new(step, new(step << 1, step << 1), MatchesEmpty: true);
    }

    private int Add(GoRegexOperation operation, int next = FailStep, int argument = 0, GoRegexRuneSet? set = null)
    {
        _instructions.Add(new(operation, next, argument, set ?? GoRegexRuneSet.Empty));
        return _instructions.Count - 1;
    }

    // Exits still to be joined up are chained through the very fields they leave from, as in Go's patchList.
    private int Exit(int exit) => (exit & 1) == 0 ? _instructions[exit >> 1].Next : _instructions[exit >> 1].Argument;

    private void SetExit(int exit, int value) =>
        _instructions[exit >> 1] = (exit & 1) == 0 ? _instructions[exit >> 1] with { Next = value } : _instructions[exit >> 1] with { Argument = value };

    private void Patch(ExitList exits, int target)
    {
        for (int exit = exits.First; exit != FailStep;)
        {
            int following = Exit(exit);
            SetExit(exit, target);
            exit = following;
        }
    }

    private ExitList Join(ExitList first, ExitList second)
    {
        SetExit(first.Last, second.First);
        return new(first.First, second.Last);
    }

    /// <summary>The ways out of a fragment, each the step's number times two, plus one when it leaves by <see cref="GoRegexInstruction.Argument"/>.</summary>
    private readonly record struct ExitList(int First, int Last);

    /// <summary>Part of a program.</summary>
    private readonly record struct Fragment(int Start, ExitList Exits, bool MatchesEmpty);
}
