namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>
/// Writes an expression as steps. <c>X{2,4}</c> is <c>XX(?:X(?:X)?)?</c> and <c>X{2,}</c> is <c>XX+</c>. <c>X*</c> is <c>(?:X+)?</c> when X can
/// match no text; when it cannot, each turn comes back to the step at which the first began. Which step a turn comes back to decides
/// what ripgrep finds, and with these it was measured to be the same (ADR-0385).
/// </summary>
internal sealed class SimulatedProgramWriter
{
    private readonly List<SimulatedStep> steps = [];

    private SimulatedProgramWriter()
    {
    }

    /// <summary>Writes an expression.</summary>
    /// <param name="root">The expression.</param>
    /// <returns>The steps, of which the first is where to start.</returns>
    public static SimulatedStep[] Write(SimulatedNode root)
    {
        SimulatedProgramWriter writer = new();
        writer.Append(root);
        writer.steps.Add(new SimulatedStep(SimulatedStepKind.Match, 0));
        return [.. writer.steps];
    }

    private void Append(SimulatedNode node)
    {
        switch (node)
        {
            case CharacterNode character:
                steps.Add(new SimulatedStep(SimulatedStepKind.Character, steps.Count + 1, Characters: character.Test));
                break;
            case PositionNode position:
                steps.Add(new SimulatedStep(SimulatedStepKind.Position, steps.Count + 1, Positions: position.Test));
                break;
            case CaptureNode capture:
                AppendCapture(2 * capture.Number);
                Append(capture.Captured);
                AppendCapture((2 * capture.Number) + 1);
                break;
            case ChoiceNode choice:
                AppendChoice(choice.Parts);
                break;
            case RepetitionNode repetition:
                AppendRepetition(repetition);
                break;
            default:
                AppendRow(((SequenceNode)node).Parts);
                break;
        }
    }

    private void AppendRow(IEnumerable<SimulatedNode> parts)
    {
        foreach (SimulatedNode part in parts)
        {
            Append(part);
        }
    }

    private void AppendCapture(int edge) => steps.Add(new SimulatedStep(SimulatedStepKind.Capture, steps.Count + 1, edge));

    private void AppendChoice(IReadOnlyList<SimulatedNode> choices)
    {
        List<int> ends = [];
        for (int choice = 0; choice < choices.Count - 1; choice++)
        {
            int fork = AppendFork();
            Append(choices[choice]);
            ends.Add(AppendFork());
            steps[fork] = steps[fork] with { Other = steps.Count };
        }

        Append(choices[^1]);
        foreach (int end in ends)
        {
            steps[end] = new SimulatedStep(SimulatedStepKind.Fork, steps.Count, steps.Count);
        }
    }

    private void AppendRepetition(RepetitionNode repetition)
    {
        SimulatedNode repeated = repetition.Repeated;
        switch (repetition)
        {
            case { Most: int most }:
                AppendRow(Enumerable.Repeat(repeated, repetition.Least));
                AppendOptional(repeated, most - repetition.Least, repetition.IsLazy);
                break;
            case { Least: > 0 }:
                AppendRow(Enumerable.Repeat(repeated, repetition.Least - 1));
                AppendOnceOrMore(repetition);
                break;
            case { Repeated.MayBeEmpty: true }:
                AppendOptional(repetition with { Least = 1 }, 1, repetition.IsLazy);
                break;
            default:
                int fork = AppendFork();
                Append(repeated);
                steps.Add(new SimulatedStep(SimulatedStepKind.Fork, fork, fork));
                steps[fork] = Fork(fork + 1, steps.Count, repetition.IsLazy);
                break;
        }
    }

    /// <summary>Writes copies of a part, each of which can be left out with those after it.</summary>
    private void AppendOptional(SimulatedNode part, int copies, bool isLazy)
    {
        List<int> forks = [];
        for (int copy = 0; copy < copies; copy++)
        {
            forks.Add(AppendFork());
            Append(part);
        }

        foreach (int fork in forks)
        {
            steps[fork] = Fork(fork + 1, steps.Count, isLazy);
        }
    }

    private void AppendOnceOrMore(RepetitionNode repetition)
    {
        int start = steps.Count;
        Append(repetition.Repeated);
        steps.Add(Fork(start, steps.Count + 1, repetition.IsLazy));
    }
    /// <summary>Adds a fork that goes on with the next step; where else it goes is filled in later.</summary>
    /// <returns>Its index.</returns>
    private int AppendFork()
    {
        steps.Add(new SimulatedStep(SimulatedStepKind.Fork, steps.Count + 1));
        return steps.Count - 1;
    }

    private static SimulatedStep Fork(int again, int leave, bool isLazy) =>
        isLazy ? new SimulatedStep(SimulatedStepKind.Fork, leave, again) : new SimulatedStep(SimulatedStepKind.Fork, again, leave);
}
