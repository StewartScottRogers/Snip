namespace Snip.Diff.Comparison;

/// <summary>
/// Chooses where a run of added or deleted lines is shown when the same edit can show it in several places: as far down as it
/// goes, unless a place higher up puts it beside a run of changes of the other file (ADR-0590).
/// </summary>
internal sealed class RunShifter
{
    private readonly int[] lines;
    private readonly bool[] changed;
    private readonly bool[] otherChanged;

    // The run being moved, [start, end), and the line of the other file that the line at end stands opposite.
    private int start;
    private int end;
    private int opposite;

    private RunShifter(int[] lines, bool[] changed, bool[] otherChanged)
    {
        this.lines = lines;
        this.changed = changed;
        this.otherChanged = otherChanged;
    }

    /// <summary>Moves the runs of one file.</summary>
    /// <param name="lines">The file's line numbers.</param>
    /// <param name="changed">Its changed lines, which are moved in place.</param>
    /// <param name="otherChanged">The other file's changed lines.</param>
    public static void Shift(int[] lines, bool[] changed, bool[] otherChanged) =>
        new RunShifter(lines, changed, otherChanged).ShiftEveryRun();

    private void ShiftEveryRun()
    {
        opposite = NextUnchanged(0);
        while (end < lines.Length)
        {
            if (changed[end])
            {
                start = end;
                while (end < lines.Length && changed[end])
                {
                    end++;
                }

                ShiftRun();
            }
            else
            {
                end++;
                opposite = NextUnchanged(opposite + 1);
            }
        }
    }

    private void ShiftRun()
    {
        int length;
        int joined;
        do
        {
            length = end - start;
            MoveUp();
            joined = HasOppositeChange() ? end : -1;
            MoveDown(ref joined);
        }
        while (length != end - start);

        while (joined >= 0 && end > joined)
        {
            StepUp();
        }
    }

    // As far up as equal lines allow, taking in every run it meets.
    private void MoveUp()
    {
        while (start > 0 && lines[start - 1] == lines[end - 1])
        {
            StepUp();
            while (start > 0 && changed[start - 1])
            {
                start--;
            }
        }
    }

    // As far down as equal lines allow, taking in every run it meets, and noting the last place beside a change of the other file.
    private void MoveDown(ref int joined)
    {
        while (end < lines.Length && lines[start] == lines[end])
        {
            changed[start++] = false;
            changed[end++] = true;
            opposite = NextUnchanged(opposite + 1);
            while (end < lines.Length && changed[end])
            {
                end++;
            }

            if (HasOppositeChange())
            {
                joined = end;
            }
        }
    }

    private void StepUp()
    {
        changed[--start] = true;
        changed[--end] = false;
        opposite = PreviousUnchanged(Math.Min(opposite, otherChanged.Length) - 1);
    }

    private bool HasOppositeChange() => opposite > 0 && opposite <= otherChanged.Length && otherChanged[opposite - 1];

    private int NextUnchanged(int index)
    {
        while (index < otherChanged.Length && otherChanged[index])
        {
            index++;
        }

        return index;
    }

    private int PreviousUnchanged(int index)
    {
        while (index > 0 && otherChanged[index])
        {
            index--;
        }

        return index;
    }
}
