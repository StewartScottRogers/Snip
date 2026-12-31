namespace Snip.Diff;

/// <summary>
/// What <c>--no-dereference</c> says of symbolic links, as the pinned diff was measured to (ADR-0597): two links are the same when
/// their targets are the same words, and a link is never the same as what is not one.
/// </summary>
/// <param name="session">The run.</param>
/// <param name="files">Says that two names are the same, and reports a path that is not there.</param>
/// <param name="windows">Whether to answer as the Windows build does.</param>
internal sealed class LinkComparison(DiffSession session, FileComparison files, bool windows)
{
    private const string StandardInput = "-";
    private const string NoSuchFile = "No such file or directory";

    /// <summary>Compares two operands, one of which may be a link.</summary>
    /// <param name="old">The first.</param>
    /// <param name="new">The second.</param>
    /// <returns><see langword="false"/> when links are followed or neither is one, so that they are compared as files.</returns>
    public bool TryCompare(DiffSide old, DiffSide @new)
    {
        if (!session.Options.NoDereference)
        {
            return false;
        }

        string? oldTarget = Target(old);
        string? newTarget = Target(@new);
        if (oldTarget is null && newTarget is null)
        {
            return false;
        }

        CompareOperands(old, @new, oldTarget, newTarget);
        return true;
    }

    /// <summary>Compares two names found in directories that are links, or one link and a name that is not there.</summary>
    /// <param name="old">The first.</param>
    /// <param name="new">The second.</param>
    /// <param name="inAbsentDirectory">Whether the directory of the name that is not there is not there either.</param>
    public void CompareInDirectory(DiffSide old, DiffSide @new, bool inAbsentDirectory)
    {
        if (old.Absent || @new.Absent)
        {
            // The pinned diff's words for a link beside nothing, which it does not take as an empty file.
            string reason = inAbsentDirectory && !windows ? "Bad file descriptor" : NoSuchFile;
            session.ComplainAbout((old.Absent ? old : @new).Path, reason);
            return;
        }

        CompareTargets(old.Path, @new.Path, session.FileSystem.LinkTarget(old.Path)!, session.FileSystem.LinkTarget(@new.Path)!);
    }

    private string? Target(DiffSide side) =>
        side.Absent || side.Path == StandardInput ? null : session.FileSystem.LinkTarget(side.Path);

    private void CompareOperands(DiffSide old, DiffSide @new, string? oldTarget, string? newTarget)
    {
        if (old.Path == StandardInput || @new.Path == StandardInput)
        {
            session.Complain("snip diff: --no-dereference does not compare standard input with a symbolic link.\n");
        }
        else if (old.Absent || @new.Absent)
        {
            ComplainOfTheMissingOne(old, @new);
        }
        else if (IsThere(old) & IsThere(@new))
        {
            CompareThere(old.Path, @new.Path, oldTarget, newTarget);
        }
    }

    // The pinned diff's words: a missing first operand beside a link is not taken as an empty file, and the link is named.
    private void ComplainOfTheMissingOne(DiffSide old, DiffSide @new) =>
        session.ComplainAbout(@new.Path, old.Absent ? "Too many levels of symbolic links" : NoSuchFile);

    // Opening what is not there says why it cannot be.
    private bool IsThere(DiffSide side)
    {
        if (session.FileSystem.Exists(side.Path) || IsProvidedNullDevice(side.Path))
        {
            return true;
        }

        files.Compare(side, side, inDirectory: false);
        return false;
    }

    private bool IsProvidedNullDevice(string path) => windows && FileComparison.IsNullDevice(path);

    private void CompareThere(string old, string @new, string? oldTarget, string? newTarget)
    {
        if (oldTarget is not null && newTarget is not null)
        {
            CompareTargets(old, @new, oldTarget, newTarget);
        }
        else if (Words(old, oldTarget) is { } first && Words(@new, newTarget) is { } second)
        {
            session.WriteDifference($"File {session.Shown(0, old)} is a {first} while file {session.Shown(1, @new)} is a {second}\n");
        }
    }

    // The words for what a path is; null when it cannot be looked at, which is complained of.
    private string? Words(string path, string? target)
    {
        if (target is null && IsProvidedNullDevice(path))
        {
            return new DiffEntry(DiffEntryKind.CharacterDevice, default, 0).Words;
        }

        try
        {
            return session.FileSystem.Look(path).Words;
        }
        catch (Exception exception) when (DiffSession.ReasonFor(exception) is { } reason)
        {
            session.ComplainAbout(path, reason);
            return null;
        }
    }

    private void CompareTargets(string old, string @new, string oldTarget, string newTarget)
    {
        if (oldTarget != newTarget)
        {
            DiffNames names = session.Names;
            session.WriteDifference(
                $"Symbolic links {names.Quoted(old)} -> {names.Quoted(oldTarget)} and {names.Quoted(@new)} -> {names.Quoted(newTarget)} differ\n");
        }
        else if (oldTarget.Contains('\uFFFD', StringComparison.Ordinal))
        {
            // Bytes that are not UTF-8 all read alike, so two such targets cannot be told apart.
            session.Complain($"snip diff: {session.Names.InMessage(old)}: a link target that is not UTF-8 is not compared.\n");
        }
        else
        {
            files.ReportIdentical(old, @new);
        }
    }
}
