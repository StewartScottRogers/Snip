using System.Text;

namespace Snip.GoRegex;

/// <summary>A compiled pattern (Go's <c>Prog</c>): the steps <see cref="GoRegexMachine"/> runs, with what lets it skip text no match starts in.</summary>
internal sealed class GoRegexProgram
{
    // Up to here noting the groups at once takes less time than a second run does.
    private const int MostGroupsNotedAtOnce = 16;

    /// <summary>Initializes a new instance of the <see cref="GoRegexProgram"/> class.</summary>
    /// <param name="instructions">The steps; the first is <see cref="GoRegexOperation.Fail"/>.</param>
    /// <param name="start">The step to start at.</param>
    /// <param name="groupCount">How many groups it captures, the whole match included.</param>
    public GoRegexProgram(GoRegexInstruction[] instructions, int start, int groupCount)
    {
        Instructions = instructions;
        Start = start;
        GroupCount = groupCount;
        IsAnchored = StartsAtTextStart();
        Prefix = LiteralPrefix();
        InstructionsWithoutNotes = groupCount > MostGroupsNotedAtOnce ? WithoutNotes() : null;
    }

    /// <summary>Gets the steps.</summary>
    public GoRegexInstruction[] Instructions { get; }

    /// <summary>Gets the steps with every one led past those that only note a position or do nothing, so they find the same match but not its groups; <see langword="null"/> for a program with few groups.</summary>
    public GoRegexInstruction[]? InstructionsWithoutNotes { get; }

    /// <summary>Gets the step to start at.</summary>
    public int Start { get; }

    /// <summary>Gets how many groups it captures, the whole match included.</summary>
    public int GroupCount { get; }

    /// <summary>Gets a value indicating whether every match starts where the text does.</summary>
    public bool IsAnchored { get; }

    /// <summary>Gets the text every match starts with, or an empty string.</summary>
    public string Prefix { get; }

    private bool StartsAtTextStart()
    {
        int step = Start;
        while (Instructions[step].Operation is GoRegexOperation.Capture or GoRegexOperation.Nothing or GoRegexOperation.Assert)
        {
            if (Instructions[step] is { Operation: GoRegexOperation.Assert, Argument: (int)GoRegexAssertion.TextStart })
            {
                return true;
            }

            step = Instructions[step].Next;
        }

        return false;
    }

    private string LiteralPrefix()
    {
        StringBuilder prefix = new();
        for (int step = AfterNotes(Start); IsLiteral(Instructions[step]); step = AfterNotes(Instructions[step].Next))
        {
            prefix.Append(char.ConvertFromUtf32(Instructions[step].Set.Ranges[0].Lo));
        }

        return prefix.ToString();
    }

    // A lone surrogate reads as U+FFFD, so searching for that one would miss some.
    private static bool IsLiteral(GoRegexInstruction instruction) =>
        instruction.Operation == GoRegexOperation.Take && instruction.Set.IsSingle && Rune.IsValid(instruction.Set.Ranges[0].Lo) && instruction.Set.Ranges[0].Lo != Rune.ReplacementChar.Value;

    private GoRegexInstruction[] WithoutNotes()
    {
        int[] after = StepsAfterNotes();
        return [.. Instructions.Select(instruction => instruction with
        {
            Next = after[instruction.Next],
            Argument = instruction.Operation == GoRegexOperation.Choose ? after[instruction.Argument] : instruction.Argument,
        })];
    }

    /// <summary>Gives for each step what <see cref="AfterNotes"/> does, going through each only once, as a pattern can have a hundred thousand in a row.</summary>
    private int[] StepsAfterNotes()
    {
        int[] after = new int[Instructions.Length];
        Stack<int> passed = new();
        for (int first = 1; first < after.Length; first++)
        {
            int step = first;
            while (after[step] == 0 && IsNote(Instructions[step]))
            {
                passed.Push(step);
                step = Instructions[step].Next;
            }

            after[step] = after[step] == 0 ? step : after[step];
            while (passed.TryPop(out int before))
            {
                after[before] = after[step];
            }
        }

        return after;
    }

    private static bool IsNote(GoRegexInstruction instruction) => instruction.Operation is GoRegexOperation.Capture or GoRegexOperation.Nothing;

    private int AfterNotes(int step)
    {
        while (IsNote(Instructions[step]))
        {
            step = Instructions[step].Next;
        }

        return step;
    }
}
