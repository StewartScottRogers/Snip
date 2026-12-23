using System.Text;

namespace Snip.GoRegex;

/// <summary>A compiled pattern (Go's <c>Prog</c>): the steps <see cref="GoRegexMachine"/> runs, with what lets it skip text no match starts in.</summary>
internal sealed class GoRegexProgram
{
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
    }

    /// <summary>Gets the steps.</summary>
    public GoRegexInstruction[] Instructions { get; }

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

    private int AfterNotes(int step)
    {
        while (Instructions[step].Operation is GoRegexOperation.Capture or GoRegexOperation.Nothing)
        {
            step = Instructions[step].Next;
        }

        return step;
    }
}
