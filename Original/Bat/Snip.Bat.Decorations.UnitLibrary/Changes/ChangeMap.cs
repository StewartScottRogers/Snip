namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// One side of a line diff: each line's identity and whether it is changed, with xdiff's group moves
/// (<c>xdiffi.c</c>) for sliding a run of changed lines over equal lines.
/// </summary>
internal sealed class ChangeMap(int[] lines)
{
    private readonly bool[] changed = new bool[lines.Length + 2];

    /// <summary>Gets the number of lines.</summary>
    public int Count => lines.Length;

    /// <summary>Gets the identity of each line: equal lines share one.</summary>
    public int[] Lines => lines;

    /// <summary>Returns whether a line, from -1 to <see cref="Count"/> (both always unchanged), is changed.</summary>
    public bool IsChanged(int line) => changed[line + 1];

    /// <summary>Marks a line changed or unchanged.</summary>
    public void Mark(int line, bool isChanged) => changed[line + 1] = isChanged;

    /// <summary>Returns the first group: the changed lines at the start, possibly none.</summary>
    public ChangeGroup FirstGroup() => new(0, EndOfRun(0));

    /// <summary>Moves to the next group, or returns <see langword="false"/> at the last.</summary>
    public bool NextGroup(ref ChangeGroup group)
    {
        if (group.End == Count)
        {
            return false;
        }

        int start = group.End + 1;
        group = new ChangeGroup(start, EndOfRun(start));
        return true;
    }

    /// <summary>Moves to the previous group, or returns <see langword="false"/> at the first.</summary>
    public bool PreviousGroup(ref ChangeGroup group)
    {
        if (group.Start == 0)
        {
            return false;
        }

        int end = group.Start - 1;
        group = new ChangeGroup(StartOfRun(end), end);
        return true;
    }

    /// <summary>Slides a group one line down when the line after it equals its first line.</summary>
    public bool SlideDown(ref ChangeGroup group)
    {
        if (group.End >= Count || lines[group.Start] != lines[group.End])
        {
            return false;
        }

        Mark(group.Start, false);
        Mark(group.End, true);
        group = new ChangeGroup(group.Start + 1, EndOfRun(group.End + 1));
        return true;
    }

    /// <summary>Slides a group one line up when the line before it equals its last line.</summary>
    public bool SlideUp(ref ChangeGroup group)
    {
        if (group.Start == 0 || lines[group.Start - 1] != lines[group.End - 1])
        {
            return false;
        }

        Mark(group.Start - 1, true);
        Mark(group.End - 1, false);
        group = new ChangeGroup(StartOfRun(group.Start - 1), group.End - 1);
        return true;
    }

    private int EndOfRun(int line)
    {
        while (IsChanged(line))
        {
            line++;
        }

        return line;
    }

    private int StartOfRun(int line)
    {
        while (IsChanged(line - 1))
        {
            line--;
        }

        return line;
    }
}

/// <summary>A run of changed lines, from <paramref name="Start"/> up to but not including <paramref name="End"/>.</summary>
/// <param name="Start">The first line of the run.</param>
/// <param name="End">The line after the run.</param>
internal readonly record struct ChangeGroup(int Start, int End)
{
    /// <summary>Gets whether the run holds no line.</summary>
    public bool IsEmpty => Start == End;
}
