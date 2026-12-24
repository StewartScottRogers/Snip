using System.Diagnostics;
using System.Globalization;

namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>Follows all ways to match through a program at once, one search after another.</summary>
/// <param name="program">The steps.</param>
/// <param name="limit">The longest one search may take.</param>
internal sealed class Simulation(SimulatedStep[] program, TimeSpan limit)
{
    /// <summary>How many steps are taken between two looks at the clock.</summary>
    private const int StepsPerLook = 1 << 20;

    // For each step the last round in which it was come to. A round is the ways at one place in the text.
    private readonly long[] lastRounds = new long[program.Length];
    private readonly Stack<(int Step, CaptureTrail? Trail)> pending = new();
    private List<Way> current = [];
    private List<Way> following = [];
    private long round;
    private int stepsSinceLook;

    /// <summary>The leftmost match at or after <paramref name="start"/>, and of those the one preferred; null when there is none.</summary>
    /// <param name="whole">The text.</param>
    /// <param name="textStart">Where the text begins, as <c>^</c> and <c>\b</c> see it.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long.</exception>
    public FoundWay? Find(string whole, int textStart, int start)
    {
        long started = Stopwatch.GetTimestamp();
        FoundWay? found = null;
        current.Clear();
        round++;
        for (int position = start; position <= whole.Length; position++)
        {
            if (found is null)
            {
                StartAt(whole, textStart, start, position);
            }
            else if (current.Count == 0)
            {
                break;
            }

            round++;
            found = Advance(whole, textStart, position) ?? found;
            (current, following) = (following, current);
            following.Clear();
            StopAfterLimit(started);
        }

        return found;
    }

    /// <summary>Adds the ways that start at a place, after all that started before, unless it is between the halves of a character.</summary>
    private void StartAt(string whole, int textStart, int start, int position)
    {
        if (position == start || position == whole.Length || !char.IsSurrogatePair(whole[position - 1], whole[position]))
        {
            Enter(current, 0, new Way(0, position, null), whole, textStart, position);
        }
    }

    /// <summary>Takes each way past the next character.</summary>
    /// <returns>The first way that is at its end, which those after it give way to; null when none is.</returns>
    private FoundWay? Advance(string whole, int textStart, int position)
    {
        foreach (Way way in current)
        {
            SimulatedStep step = program[way.Step];
            if (step.Characters is not CharacterTest characters)
            {
                return new FoundWay(way.Start, position, way.Trail);
            }

            if (position < whole.Length && characters.Matches(whole[position]))
            {
                Enter(following, step.Next, way, whole, textStart, position + 1);
            }
        }

        return null;
    }

    /// <summary>Goes from a step to all that can be come to without a character, preferred ones first, and each only once in a round.</summary>
    private void Enter(List<Way> ways, int first, Way from, string whole, int textStart, int position)
    {
        pending.Push((first, from.Trail));
        while (pending.TryPop(out (int Step, CaptureTrail? Trail) next))
        {
            if (lastRounds[next.Step] == round)
            {
                continue;
            }

            lastRounds[next.Step] = round;
            stepsSinceLook++;
            SimulatedStep step = program[next.Step];
            switch (step.Kind)
            {
                case SimulatedStepKind.Fork:
                    pending.Push((step.Other, next.Trail));
                    pending.Push((step.Next, next.Trail));
                    break;
                case SimulatedStepKind.Capture:
                    pending.Push((step.Next, new CaptureTrail(step.Other, position, next.Trail)));
                    break;
                case SimulatedStepKind.Position:
                    if (step.Positions!.Matches(whole.AsSpan(textStart), position - textStart))
                    {
                        pending.Push((step.Next, next.Trail));
                    }

                    break;
                default:
                    ways.Add(new Way(next.Step, from.Start, next.Trail));
                    break;
            }
        }
    }

    private void StopAfterLimit(long started)
    {
        if (stepsSinceLook < StepsPerLook)
        {
            return;
        }

        stepsSinceLook = 0;
        if (Stopwatch.GetElapsedTime(started) > limit)
        {
            throw new PatternSearchException(string.Create(CultureInfo.InvariantCulture, $"one search with the pattern took longer than {limit.TotalSeconds} seconds"));
        }
    }

    /// <summary>A way to match that waits for the next character, or is at its end.</summary>
    /// <param name="Step">The step it has come to.</param>
    /// <param name="Start">Where the match starts.</param>
    /// <param name="Trail">Where groups started and ended; null when it met none.</param>
    private readonly record struct Way(int Step, int Start, CaptureTrail? Trail);
}
