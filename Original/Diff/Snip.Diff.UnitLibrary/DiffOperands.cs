namespace Snip.Diff;

/// <summary>
/// Decides what the two operands stand for and compares it: two files, two directories, or beside a directory the file of the
/// other operand's name inside it. With <c>-N</c>, an operand that is not there beside one that is counts as empty.
/// </summary>
/// <param name="session">The run.</param>
/// <param name="files">Compares two files.</param>
/// <param name="directories">Compares two directories.</param>
/// <param name="windows">Whether names are divided by <c>\</c> too, and <c>/dev/null</c> is to be provided.</param>
internal sealed class DiffOperands(DiffSession session, FileComparison files, DirectoryComparison directories, bool windows)
{
    private const string StandardInput = "-";

    private readonly LinkComparison links = new(session, files, windows);

    private IDiffFileSystem FileSystem => session.FileSystem;

    /// <summary>Compares the operands.</summary>
    /// <param name="old">The first operand.</param>
    /// <param name="new">The second operand.</param>
    public void Compare(string old, string @new)
    {
        if (old == @new && (old == StandardInput || FileSystem.Exists(old)))
        {
            CompareWithItself(old);
            return;
        }

        bool oldIsDirectory = FileSystem.IsDirectory(old);
        bool newIsDirectory = FileSystem.IsDirectory(@new);
        if (oldIsDirectory && newIsDirectory)
        {
            CompareDirectories(new DiffSide(old), new DiffSide(@new));
        }
        else if (oldIsDirectory || newIsDirectory)
        {
            CompareWithDirectory(old, @new, oldIsDirectory);
        }
        else
        {
            CompareFiles(old, @new);
        }
    }

    // The same words name the same thing, which diff does not read.
    private void CompareWithItself(string path)
    {
        if (IsUnfollowedLink(path))
        {
            // A link's lines are not read, so none are written, whatever the format.
            files.ReportIdentical(path, path);
        }
        else if (!FileSystem.IsDirectory(path))
        {
            files.CompareWithItself(path);
        }
        else if (session.Options.Format == DiffFormat.Grouped)
        {
            RefuseDirectories();
        }
    }

    private bool IsUnfollowedLink(string path) =>
        session.Options.NoDereference && path != StandardInput && FileSystem.LinkTarget(path) is not null;

    // Two names that are not directories: links under --no-dereference, else files.
    private void CompareNonDirectories(DiffSide old, DiffSide @new)
    {
        if (!links.TryCompare(old, @new))
        {
            files.Compare(old, @new, inDirectory: false);
        }
    }

    // The group and line formats write one file's worth of output, so diff refuses them two directories.
    private void RefuseDirectories() => session.Complain("diff: -D option not supported with directories\n");

    private void CompareDirectories(DiffSide old, DiffSide @new)
    {
        if (session.Options.Format == DiffFormat.Grouped)
        {
            RefuseDirectories();
        }
        else
        {
            directories.Compare(old, @new);
        }
    }

    private void CompareFiles(string old, string @new)
    {
        DiffOptions options = session.Options;
        bool oldAbsent = (options.NewFile || options.UnidirectionalNewFile) && IsMissing(old) && !IsMissing(@new);
        bool newAbsent = options.NewFile && IsMissing(@new) && !IsMissing(old);
        CompareNonDirectories(new DiffSide(old, oldAbsent), new DiffSide(@new, newAbsent));
    }

    private bool IsMissing(string path) =>
        path != StandardInput && !(windows && FileComparison.IsNullDevice(path)) && !FileSystem.Exists(path);

    private void CompareWithDirectory(string old, string @new, bool oldIsDirectory)
    {
        string file = oldIsDirectory ? @new : old;
        if (IsMissing(file))
        {
            CompareMissingWithDirectory(old, @new, oldIsDirectory);
        }
        else if (file == StandardInput)
        {
            session.Complain("diff: cannot compare '-' to a directory\n");
        }
        else
        {
            CompareWithFileInside(Inside(oldIsDirectory ? old : @new, file), file, oldIsDirectory);
        }
    }

    private void CompareWithFileInside(string inside, string file, bool oldIsDirectory)
    {
        bool mayBeAbsent = session.Options.NewFile || (oldIsDirectory && session.Options.UnidirectionalNewFile);
        DiffSide found = new(inside, mayBeAbsent && IsMissing(inside));
        DiffSide given = new(file);
        (DiffSide first, DiffSide second) = oldIsDirectory ? (found, given) : (given, found);

        // diff does not quote the path in this message.
        if (FileSystem.IsDirectory(inside))
        {
            session.Complain($"diff: {inside}: Is a directory\n");
        }
        else
        {
            CompareNonDirectories(first, second);
        }
    }

    // A file that is not there is reported by its own name, unless it may count as an empty directory or diff says otherwise.
    private void CompareMissingWithDirectory(string old, string @new, bool oldIsDirectory)
    {
        if (oldIsDirectory)
        {
            CompareDirectoryWithMissing(old, @new);
        }
        else if (session.Options.NewFile || session.Options.UnidirectionalNewFile)
        {
            session.ComplainAbout(@new, "Is a directory");
        }
        else
        {
            ReportMissing(old);
        }
    }

    private void CompareDirectoryWithMissing(string directory, string missing)
    {
        if (session.Options.NewFile)
        {
            CompareDirectories(new DiffSide(directory), new DiffSide(missing, Absent: true));
        }
        else
        {
            ReportMissing(missing);
        }
    }

    // Opening it says why it cannot be.
    private void ReportMissing(string path) => files.Compare(new DiffSide(path), new DiffSide(path), inDirectory: false);

    // The path of the file in the directory that has the other operand's name, in another case when that is allowed and none has it.
    private string Inside(string directory, string file)
    {
        char[] separators = windows ? ['/', '\\'] : ['/'];
        string name = file[(file.LastIndexOfAny(separators) + 1)..];
        string start = directory.TrimEnd(separators);
        string same = $"{start}/{name}";
        return session.Options.IgnoreFileNameCase && !FileSystem.Exists(same) ? $"{start}/{InAnotherCase(directory, name)}" : same;
    }

    // A directory that cannot be listed leaves the name as it is, and opening it then says why.
    private string InAnotherCase(string directory, string name)
    {
        try
        {
            return FileSystem.List(directory)
                .Where(listed => listed.Equals(name, StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)
                .FirstOrDefault(name);
        }
        catch (Exception exception) when (DiffSession.ReasonFor(exception) is not null)
        {
            return name;
        }
    }
}
