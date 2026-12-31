using System.Globalization;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>diff's normal format: <c>2a3</c>, <c>1,2d0</c> or <c>3c3</c>, then the lines marked <c>&lt;</c> and <c>&gt;</c>.</summary>
internal static class NormalFormat
{
    /// <summary>Writes every run.</summary>
    /// <param name="files">The compared files.</param>
    public static void Write(DiffFiles files)
    {
        foreach (ChangedRun run in files.Runs)
        {
            files.Output.Write(Header(run));
            files.WriteLines(files.Old, run.OldStart, run.OldEnd, "< ");
            if (run is { OldCount: > 0, NewCount: > 0 })
            {
                files.Output.Write("---\n");
            }

            files.WriteLines(files.New, run.NewStart, run.NewEnd, "> ");
        }
    }

    private static string Header(ChangedRun run)
    {
        char letter = run.OldCount == 0 ? 'a' : run.NewCount == 0 ? 'd' : 'c';
        return $"{Range(run.OldStart, run.OldCount)}{letter}{Range(run.NewStart, run.NewCount)}\n";
    }

    // Lines are numbered from 1; a side with none names the line it follows.
    private static string Range(int start, int count) => count > 1
        ? string.Create(CultureInfo.InvariantCulture, $"{start + 1},{start + count}")
        : (start + count).ToString(CultureInfo.InvariantCulture);
}
