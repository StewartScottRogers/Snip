using System.Globalization;
using System.Text;

namespace Snip.RustRegex;

/// <summary>
/// The part of a regex crate error that shows the pattern: on one line with carets under what is at fault, or, for a pattern with line
/// feeds, its numbered lines between two rules, and where a part at fault that runs over several lines begins and ends (ADR-0373).
/// </summary>
public static class PatternExcerpt
{
    private const int RuleLength = 79;
    private const string Indent = "    ";

    /// <summary>Shows <paramref name="pattern"/>, ending in a line feed.</summary>
    /// <param name="pattern">The pattern as the regex crate sees it.</param>
    /// <param name="spans">The parts at fault, in the order they have in the pattern.</param>
    public static string Show(string pattern, IReadOnlyList<Range> spans)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(spans);
        PlacedSpan[] placed = [.. spans.Select(span => Place(pattern, span))];
        return pattern.Contains('\n', StringComparison.Ordinal)
            ? ShowLines(pattern, placed)
            : $"{Indent}{pattern}\n{Indent}{Carets(placed)}\n";
    }

    private static string ShowLines(string pattern, PlacedSpan[] spans)
    {
        string rule = new string('~', RuleLength) + "\n";
        string[] lines = pattern.Split('\n');
        int width = lines.Length.ToString(CultureInfo.InvariantCulture).Length;

        // The line feed at the end of a pattern counts for the width of the numbers, but the empty line after it is not shown.
        int shown = lines[^1].Length == 0 ? lines.Length - 1 : lines.Length;
        StringBuilder text = new(rule);
        for (int line = 1; line <= shown; line++)
        {
            string number = line.ToString(CultureInfo.InvariantCulture).PadLeft(width);
            text.Append(number).Append(": ").Append(WithoutCarriageReturn(lines, line - 1)).Append('\n');
            PlacedSpan[] here = [.. spans.Where(span => span.Line == line && span.EndLine == line)];
            if (here.Length > 0)
            {
                text.Append(' ', width + 2).Append(Carets(here)).Append('\n');
            }
        }

        text.Append(rule);
        foreach (PlacedSpan span in spans.Where(span => span.Line != span.EndLine))
        {
            text.Append(CultureInfo.InvariantCulture, $"on line {span.Line} (column {span.Column + 1}) through line {span.EndLine} (column {span.EndColumn})\n");
        }

        return text.ToString();
    }

    /// <summary>A line without the carriage return that ends it together with its line feed.</summary>
    private static string WithoutCarriageReturn(string[] lines, int index) =>
        index < lines.Length - 1 && lines[index].EndsWith('\r') ? lines[index][..^1] : lines[index];

    private static string Carets(IEnumerable<PlacedSpan> spans)
    {
        StringBuilder carets = new();
        foreach (PlacedSpan span in spans)
        {
            carets.Append(' ', Math.Max(0, span.Column - carets.Length)).Append('^', Math.Max(1, span.EndColumn - span.Column));
        }

        return carets.ToString();
    }

    private static PlacedSpan Place(string pattern, Range span)
    {
        int start = Math.Min(span.Start.Value, pattern.Length);
        int end = Math.Min(span.End.Value, pattern.Length);
        (int line, int column) = PlaceOf(pattern, start);
        (int endLine, int endColumn) = PlaceOf(pattern, end);
        return new PlacedSpan(line, column, endLine, endColumn);
    }

    /// <summary>The number of the line <paramref name="index"/> is in, and how many characters, not UTF-16 units, come before it there.</summary>
    private static (int Line, int Column) PlaceOf(string pattern, int index)
    {
        ReadOnlySpan<char> before = pattern.AsSpan(0, index);
        int column = 0;
        foreach (Rune _ in before[(before.LastIndexOf('\n') + 1)..].EnumerateRunes())
        {
            column++;
        }

        return (before.Count('\n') + 1, column);
    }

    /// <summary>Where a part at fault is. Lines count from 1; the columns are how many characters come before the part's start and its end.</summary>
    private readonly record struct PlacedSpan(int Line, int Column, int EndLine, int EndColumn);
}
