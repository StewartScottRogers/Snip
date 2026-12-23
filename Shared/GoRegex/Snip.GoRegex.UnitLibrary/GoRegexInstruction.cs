namespace Snip.GoRegex;

/// <summary>What one step of a program does (Go's <c>InstOp</c>).</summary>
internal enum GoRegexOperation
{
    /// <summary>Gives up; the program's first instruction, so 0 names no other.</summary>
    Fail,

    /// <summary>Goes on without doing anything.</summary>
    Nothing,

    /// <summary>Tries <see cref="GoRegexInstruction.Next"/>, then <see cref="GoRegexInstruction.Argument"/>.</summary>
    Choose,

    /// <summary>Notes the position in the capture slot <see cref="GoRegexInstruction.Argument"/>.</summary>
    Capture,

    /// <summary>Goes on where the <see cref="GoRegexAssertion"/> <see cref="GoRegexInstruction.Argument"/> holds.</summary>
    Assert,

    /// <summary>Takes one code point of <see cref="GoRegexInstruction.Set"/>.</summary>
    Take,

    /// <summary>Ends with a match.</summary>
    Match,
}

/// <summary>One step of a program (Go's <c>Inst</c>).</summary>
/// <param name="Operation">What it does.</param>
/// <param name="Next">The step after it.</param>
/// <param name="Argument">The other choice, the capture slot or the assertion.</param>
/// <param name="Set">The code points it takes.</param>
internal readonly record struct GoRegexInstruction(GoRegexOperation Operation, int Next, int Argument, GoRegexRuneSet Set);
