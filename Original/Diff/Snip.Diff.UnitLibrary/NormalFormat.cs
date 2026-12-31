using System.Globalization;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>diff's normal format: <c>2a3</c>, <c>1,2d0</c> or <c>3c3</c>, then the lines marked <c>&lt;</c> and <c>&gt;</c>.</summary>
internal static class NormalFormat
{
    /// <summary>Writes every run that is not ignorable.</summary>
    /// <param name="files">The compared files.</param>
    public static void Write(DiffFiles files)
    {
        foreach (ChangedRun run in files.Runs.Where(run => !run.Ignorable))
        {
            files.Paint.Write(DiffColour.Line, $"{Range(run.OldStart, run.OldCount)}{Letter(run)}{Range(run.NewStart, run.NewCount)}");
            files.Output.Write("\n");
            files.WriteLines(files.Old, run.OldStart, run.OldEnd, "< ", DiffColour.Deleted);
            if (run is { OldCount: > 0, NewCount: > 0 })
            {
                files.Output.Write("---\n");
            }

            files.WriteLines(files.New, run.NewStart, run.NewEnd, "> ", DiffColour.Added);
        }
    }

    /// <summary>The letter of a run's command: added, deleted or changed.</summary>
    /// <param name="run">The run.</param>
    /// <returns><c>a</c>, <c>d</c> or <c>c</c>.</returns>
    public static char Letter(ChangedRun run) => run.OldCount == 0 ? 'a' : run.NewCount == 0 ? 'd' : 'c';

    /// <summary>Lines numbered from 1; a side with none names the line it follows.</summary>
    /// <param name="start">The first line, from 0.</param>
    /// <param name="count">How many.</param>
    /// <param name="between">What stands between the first and the last.</param>
    /// <returns>The range.</returns>
    public static string Range(int start, int count, char between = ',') => count > 1
        ? string.Create(CultureInfo.InvariantCulture, $"{start + 1}{between}{start + count}")
        : (start + count).ToString(CultureInfo.InvariantCulture);
}
