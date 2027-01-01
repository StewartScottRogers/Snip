using Snip.Walk;

namespace Snip.Diff;

/// <summary>
/// Compares two directories name by name, in the order DirectoryNames gives, and with <c>-r</c> the directories in them. The
/// directories being walked are held in a list of its own, not on the call stack, so that no tree is too deep. A directory that
/// holds itself on both sides ends that branch. It only reads.
/// </summary>
/// <param name="session">The run.</param>
/// <param name="files">Compares the files found.</param>
/// <param name="excluded">The names that are not compared.</param>
/// <param name="windows">Whether names are divided by <c>\</c> too.</param>
internal sealed class DirectoryComparison(DiffSession session, FileComparison files, ExcludedNames excluded, bool windows)
{
    private readonly LinkComparison links = new(session, files, windows);
    private readonly Stack<Level> levels = new();
    private readonly DirectoryNames names = new(session.Options.IgnoreFileNameCase);
    private readonly HashSet<FileIdentity> oldAbove = [];
    private readonly HashSet<FileIdentity> newAbove = [];

    /// <summary>Compares two directories, one of which may be absent.</summary>
    /// <param name="old">The first directory.</param>
    /// <param name="new">The second directory.</param>
    public void Compare(DiffSide old, DiffSide @new)
    {
        Enter(old, @new, Look(old), Look(@new));
        while (levels.TryPeek(out Level? level))
        {
            session.Cancellation.ThrowIfCancellationRequested();
            if (level.Names.MoveNext())
            {
                CompareName(level, level.Names.Current.Old, level.Names.Current.New);
            }
            else
            {
                Leave(levels.Pop());
            }
        }
    }

    // What an existing side leads to; null for an absent one and for one that cannot be read, which is complained of.
    private DiffEntry? Look(DiffSide side)
    {
        if (side.Absent)
        {
            return null;
        }

        try
        {
            return session.FileSystem.Look(side.Path);
        }
        catch (Exception exception) when (DiffSession.ReasonFor(exception) is { } reason)
        {
            session.ComplainAbout(side.Path, reason);
            return null;
        }
    }

    private void Enter(DiffSide old, DiffSide @new, DiffEntry? oldEntry, DiffEntry? newEntry)
    {
        if (Loops(old, oldEntry, oldAbove) && Loops(@new, newEntry, newAbove))
        {
            session.ComplainAbout(old.Path, "recursive directory loop");
            return;
        }

        if (ListNames(old) is { } oldNames && ListNames(@new) is { } newNames)
        {
            levels.Push(new Level(
                old,
                @new,
                Add(oldAbove, oldEntry),
                Add(newAbove, newEntry),
                ((IEnumerable<(string? Old, string? New)>)FromStart(names.Pair(oldNames, newNames))).GetEnumerator()));
        }
    }

    // -S leaves out the names before it, in the two directories compared but not in those inside them.
    private List<(string? Old, string? New)> FromStart(List<(string? Old, string? New)> pairs)
    {
        if (levels.Count == 0 && session.Options.StartingFile is { } start)
        {
            string key = names.Key(start);
            pairs.RemoveAll(pair => string.CompareOrdinal(names.Key(pair.Old ?? pair.New!), key) < 0);
        }

        return pairs;
    }

    // A side that is absent goes as deep as the other one does.
    private static bool Loops(DiffSide side, DiffEntry? entry, HashSet<FileIdentity> above) =>
        side.Absent || (entry is { } found && above.Contains(found.Identity));

    private static FileIdentity? Add(HashSet<FileIdentity> above, DiffEntry? entry) =>
        entry is { } found && above.Add(found.Identity) ? found.Identity : null;

    private void Leave(Level level)
    {
        level.Names.Dispose();
        Remove(oldAbove, level.OldAdded);
        Remove(newAbove, level.NewAdded);
    }

    private static void Remove(HashSet<FileIdentity> above, FileIdentity? added)
    {
        if (added is { } identity)
        {
            above.Remove(identity);
        }
    }

    private List<string>? ListNames(DiffSide side)
    {
        List<string> listed = [];
        if (side.Absent)
        {
            return listed;
        }

        try
        {
            foreach (string name in session.FileSystem.List(side.Path))
            {
                session.Cancellation.ThrowIfCancellationRequested();
                if (!excluded.Excludes(name))
                {
                    listed.Add(name);
                }
            }

            return listed;
        }
        catch (Exception exception) when (DiffSession.ReasonFor(exception) is { } reason)
        {
            session.ComplainAbout(side.Path, reason);
            return null;
        }
    }

    // Each side is named as it is there; a name one side lacks is taken to be as the other has it.
    private void CompareName(Level level, string? oldName, string? newName)
    {
        bool inOld = oldName is not null;
        bool inNew = newName is not null;
        if (!IsCompared(inOld, inNew))
        {
            string directory = inOld ? level.Old.Path : level.New.Path;
            session.WriteDifference($"Only in {session.Names.InMessage(directory)}: {session.Names.InMessage(oldName ?? newName!)}\n");
            return;
        }

        CompareEntries(
            level,
            new DiffSide(Inside(level.Old.Path, oldName ?? newName!), !inOld),
            new DiffSide(Inside(level.New.Path, newName ?? oldName!), !inNew));
    }

    // A name on one side alone is compared when the side without it may count as empty.
    private bool IsCompared(bool inOld, bool inNew)
    {
        DiffOptions options = session.Options;
        return (inOld || options.UnidirectionalNewFile || options.NewFile) && (inNew || options.NewFile);
    }

    private string Inside(string directory, string name) =>
        directory.EndsWith('/') || (windows && directory.EndsWith('\\')) ? directory + name : $"{directory}/{name}";

    // Both names are looked at, so that each that cannot be is complained of.
    private void CompareEntries(Level level, DiffSide old, DiffSide @new)
    {
        DiffEntry? oldEntry = Look(old);
        DiffEntry? newEntry = Look(@new);
        if ((oldEntry is null && !old.Absent) || (newEntry is null && !@new.Absent))
        {
            return;
        }

        // What is absent is taken to be what the other side is.
        DiffEntry first = oldEntry ?? newEntry!.Value;
        DiffEntry second = newEntry ?? first;
        CompareLinksOrFound(level, old, @new, first, second);
    }

    private void CompareLinksOrFound(Level level, DiffSide old, DiffSide @new, DiffEntry first, DiffEntry second)
    {
        if (first.Kind == DiffEntryKind.SymbolicLink && second.Kind == DiffEntryKind.SymbolicLink)
        {
            links.CompareInDirectory(old, @new, IsInAbsentDirectory(level, old, @new));
        }
        else
        {
            CompareFound(old, @new, first, second);
        }
    }

    // Whether the name that is not there is in a directory that is not there either.
    private static bool IsInAbsentDirectory(Level level, DiffSide old, DiffSide @new) =>
        (old.Absent && level.Old.Absent) || (@new.Absent && level.New.Absent);

    private void CompareFound(DiffSide old, DiffSide @new, DiffEntry first, DiffEntry second)
    {
        if (first.Kind == DiffEntryKind.Directory && second.Kind == DiffEntryKind.Directory)
        {
            CompareDirectories(old, @new, first, second);
        }
        else if (first.Kind == DiffEntryKind.File && second.Kind == DiffEntryKind.File)
        {
            files.Compare(old, @new, inDirectory: true);
        }
        else
        {
            session.WriteDifference(
                $"File {session.Shown(0, old.Path)} is a {first.Words} while file {session.Shown(1, @new.Path)} is a {second.Words}\n");
        }
    }

    private void CompareDirectories(DiffSide old, DiffSide @new, DiffEntry oldEntry, DiffEntry newEntry)
    {
        if (!session.Options.Recursive)
        {
            session.WriteLine($"Common subdirectories: {session.Names.InMessage(old.Path)} and {session.Names.InMessage(@new.Path)}\n");
            return;
        }

        Enter(old, @new, old.Absent ? null : oldEntry, @new.Absent ? null : newEntry);
    }

    private sealed record Level(
        DiffSide Old,
        DiffSide New,
        FileIdentity? OldAdded,
        FileIdentity? NewAdded,
        IEnumerator<(string? Old, string? New)> Names);
}
