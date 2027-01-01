using System.Globalization;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>The formats that are commands to an editor: ed's (<c>-e</c>), the same in order (<c>-f</c>) and RCS's (<c>-n</c>).</summary>
internal static class ScriptFormats
{
    /// <summary>
    /// Writes a script <c>ed</c> turns the first file into the second with: the last change first, so that earlier line numbers
    /// stay right. A line that is a dot alone would end the lines added, so it is added as two and one taken away.
    /// </summary>
    /// <param name="files">The compared files.</param>
    public static void WriteEd(DiffFiles files)
    {
        foreach (ChangedRun run in Shown(files).Reverse())
        {
            files.Output.Write($"{NormalFormat.Range(run.OldStart, run.OldCount)}{NormalFormat.Letter(run)}\n");
            if (run.NewCount > 0)
            {
                WriteEdLines(files, run);
            }
        }
    }

    private static void WriteEdLines(DiffFiles files, ChangedRun run)
    {
        bool adding = true;
        for (int index = run.NewStart; index < run.NewEnd; index++)
        {
            if (!adding)
            {
                files.Output.Write("a\n");
                adding = true;
            }

            if (IsDot(files.New[index].Span))
            {
                files.Output.Write("..\n.\ns/.//\n");
                adding = false;
            }
            else
            {
                WriteWholeLine(files, index);
            }
        }

        if (adding)
        {
            files.Output.Write(".\n");
        }
    }

    private static bool IsDot(ReadOnlySpan<byte> line) => line.TrimEnd((byte)'\n').SequenceEqual("."u8);

    /// <summary>Writes the changes in order, the letter first; diff's <c>-f</c>.</summary>
    /// <param name="files">The compared files.</param>
    public static void WriteForwardEd(DiffFiles files)
    {
        foreach (ChangedRun run in Shown(files))
        {
            files.Output.Write($"{NormalFormat.Letter(run)}{NormalFormat.Range(run.OldStart, run.OldCount, ' ')}\n");
            if (run.NewCount == 0)
            {
                continue;
            }

            for (int index = run.NewStart; index < run.NewEnd; index++)
            {
                WriteWholeLine(files, index);
            }

            files.Output.Write(".\n");
        }
    }

    /// <summary>Writes RCS's commands: a change is a deletion and an addition, and each names its count of lines.</summary>
    /// <param name="files">The compared files.</param>
    public static void WriteRcs(DiffFiles files)
    {
        foreach (ChangedRun run in Shown(files))
        {
            if (run.OldCount > 0)
            {
                files.Output.Write(string.Create(CultureInfo.InvariantCulture, $"d{run.OldStart + 1} {run.OldCount}\n"));
            }

            if (run.NewCount > 0)
            {
                files.Output.Write(string.Create(CultureInfo.InvariantCulture, $"a{run.OldEnd} {run.NewCount}\n"));
                for (int index = run.NewStart; index < run.NewEnd; index++)
                {
                    files.Lines.Write(string.Empty, files.New[index].Span);
                    files.Output.EndLine();
                }
            }
        }
    }

    private static IEnumerable<ChangedRun> Shown(DiffFiles files) => files.Runs.Where(run => !run.Ignorable);

    // ed reads whole lines, so a last one without a newline is given one.
    private static void WriteWholeLine(DiffFiles files, int index)
    {
        files.Lines.Write(string.Empty, files.New[index].Span);
        if (!files.New.EndsWithNewline(index))
        {
            files.Output.Write("\n");
        }

        files.Output.EndLine();
    }
}
