using System.Globalization;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>The unified format: each hunk's lines of both files together.</summary>
internal static class UnifiedFormat
{
    /// <summary>Writes every hunk.</summary>
    /// <param name="files">The compared files.</param>
    /// <param name="context">The unchanged lines shown before and after a change.</param>
    /// <param name="headings">What heads each hunk.</param>
    public static void Write(DiffFiles files, int context, HunkHeadings headings)
    {
        foreach (Hunk hunk in Hunks.Of(files, context))
        {
            files.Paint.Write(DiffColour.Line, $"@@ -{Range(hunk.OldStart, hunk.OldEnd)} +{Range(hunk.NewStart, hunk.NewEnd)} @@");
            if (headings.Before(hunk.OldStart) is { } heading)
            {
                files.Output.Write(" ");
                files.Output.Write(heading.Span);
            }

            files.Output.Write("\n");
            WriteHunk(files, hunk);
        }
    }

    private static void WriteHunk(DiffFiles files, Hunk hunk)
    {
        int shown = hunk.OldStart;
        for (int index = hunk.First; index <= hunk.Last; index++)
        {
            ChangedRun run = files.Runs[index];
            files.WriteLines(files.Old, shown, run.OldStart, " ");
            files.WriteLines(files.Old, run.OldStart, run.OldEnd, "-", DiffColour.Deleted);
            files.WriteLines(files.New, run.NewStart, run.NewEnd, "+", DiffColour.Added);
            shown = run.OldEnd;
        }

        files.WriteLines(files.Old, shown, hunk.OldEnd, " ");
    }

    // One line is its number; none is the line it follows and 0.
    private static string Range(int start, int end) => (end - start) switch
    {
        0 => string.Create(CultureInfo.InvariantCulture, $"{start},0"),
        1 => (start + 1).ToString(CultureInfo.InvariantCulture),
        int count => string.Create(CultureInfo.InvariantCulture, $"{start + 1},{count}"),
    };
}
