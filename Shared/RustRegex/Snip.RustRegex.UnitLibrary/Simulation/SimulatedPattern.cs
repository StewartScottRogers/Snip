using System.Text.RegularExpressions;

namespace Snip.RustRegex.Simulation;

/// <summary>
/// An expression in which something that can match no text is repeated, such as <c>(?:a|)+</c>. .NET leaves such a repetition after a turn that
/// matched no text, or fails; ripgrep then still tries what is left of it. So all ways to match are followed here at once, character by
/// character and in the order they are preferred, and of those that come to the same step at the same place only the first goes on. That is what
/// ripgrep was measured to find (ADR-0385), in time linear in the text. Any number of threads may search at once.
/// </summary>
public sealed class SimulatedPattern
{
    /// <summary>A repetition of a group or a place in the text, white space and comments of <c>(?x)</c> between them: few patterns have one.</summary>
    private static readonly Regex RepeatedGroupOrPosition = new(@"(?:\)|[$^]|\\[bBAz])(?:\s|\#[^\n]*\n)*[*+?{]", RegexOptions.CultureInvariant);

    private readonly SimulatedStep[] program;
    private readonly IReadOnlyDictionary<string, int> groupNumbers;
    private readonly TimeSpan limit;

    // What the last search worked with, for the next one.
    private Simulation? idle;

    private SimulatedPattern(SimulatedExpressionReader expression, TimeSpan limit)
    {
        program = SimulatedProgramWriter.Write(expression.Root);
        groupNumbers = expression.GroupNumbers;
        this.limit = limit;
    }

    /// <summary>Reads an expression.</summary>
    /// <param name="expression">A valid .NET expression, whose groups have the numbers in which they open, and no larger than the size limit of the program that asks takes.</param>
    /// <param name="options">Its options.</param>
    /// <param name="limit">The longest one search may take.</param>
    public static SimulatedPattern Read(string expression, RegexOptions options, TimeSpan limit) => new(new SimulatedExpressionReader(expression, options), limit);

    /// <summary>Reads an expression; null when it repeats nothing that can match no text, which .NET matches as ripgrep does.</summary>
    /// <param name="expression">A valid .NET expression, whose groups have the numbers in which they open, and no larger than the size limit of the program that asks takes.</param>
    /// <param name="options">Its options.</param>
    /// <param name="limit">The longest one search may take.</param>
    public static SimulatedPattern? ReadIfNeeded(string expression, RegexOptions options, TimeSpan limit)
    {
        if (!RepeatedGroupOrPosition.IsMatch(expression))
        {
            return null;
        }

        SimulatedExpressionReader reader = new(expression, options);
        return reader.RepeatsWhatMayBeEmpty ? new SimulatedPattern(reader, limit) : null;
    }

    /// <summary>The leftmost match at or after <paramref name="start"/>; null when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <param name="textStart">Where the text begins, as <c>^</c> and <c>\b</c> see it.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="TimeoutException">The search took too long.</exception>
    public SimulatedMatch? Find(string text, int textStart, int start)
    {
        Simulation simulation = Interlocked.Exchange(ref idle, null) ?? new Simulation(program, limit);
        SimulatedMatch? found = simulation.Find(text, textStart, start) is FoundWay way
            ? new SimulatedMatch(way, groupNumbers)
            : null;
        idle = simulation;
        return found;
    }
}
