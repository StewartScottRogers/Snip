using System.Text;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>Compares two files and writes how they differ.</summary>
/// <param name="session">The run.</param>
/// <param name="content">Reads what the files hold.</param>
/// <param name="clock">Dates standard input and the local time zone.</param>
/// <param name="input">Standard input.</param>
/// <param name="timestamps">Formats a header's time.</param>
/// <param name="windows">Whether <c>/dev/null</c> is to be provided.</param>
internal sealed class FileComparison(
    DiffSession session,
    DiffContent content,
    TimeProvider clock,
    TextReader input,
    DiffTimestamps timestamps,
    bool windows)
{
    private const string StandardInput = "-";

    /// <summary>Compares two files, reporting each that cannot be opened.</summary>
    /// <param name="old">The first file.</param>
    /// <param name="new">The second file.</param>
    /// <param name="inDirectory">Whether they were found in directories, so that a difference is headed by a command line.</param>
    public void Compare(DiffSide old, DiffSide @new, bool inDirectory)
    {
        using DiffInput? first = TryOpen(old);
        using DiffInput? second = TryOpen(@new, windows && old.Absent && !inDirectory);
        if (first is not null && second is not null)
        {
            CompareOpened(first, second, inDirectory);
        }
    }

    private void CompareOpened(DiffInput old, DiffInput @new, bool inDirectory)
    {
        try
        {
            CompareContents(old, @new, inDirectory);
        }
        catch (DiffTroubleException trouble)
        {
            session.Complain(trouble.Message);
        }
    }

    private void CompareContents(DiffInput old, DiffInput @new, bool inDirectory)
    {
        DiffOptions options = session.Options;

        // Both first blocks are read, so neither side is skipped by the first one being binary.
        bool binary = !options.Text && (content.IsBinary(old) | content.IsBinary(@new));
        if (binary || (options.Brief && !options.IgnoresSomething))
        {
            CompareBytes(old, @new);
            return;
        }

        CompareLines(old, @new, inDirectory);
    }

    private void CompareBytes(DiffInput old, DiffInput @new)
    {
        if (content.HaveSameBytes(old, @new))
        {
            ReportIdentical(old.Name, @new.Name);
            return;
        }

        string words = session.Options.Brief ? "Files" : "Binary files";
        session.WriteDifference($"{words} {session.Shown(0, old.Name)} and {session.Shown(1, @new.Name)} differ\n");
    }

    private void CompareLines(DiffInput old, DiffInput @new, bool inDirectory)
    {
        DiffOptions options = session.Options;
        LineSet oldLines = content.ReadLines(old, options.StripTrailingCr);
        LineSet newLines = content.ReadLines(@new, options.StripTrailingCr);
        LineKey key = new(options.Ignore, session.Names.IsUtf8Locale);
        IReadOnlyList<ChangedRun> runs = LineComparison.Compare(oldLines, newLines, options.Context ?? 0, key, session.Cancellation);
        if (runs.Count == 0)
        {
            ReportIdentical(old.Name, @new.Name);
        }
        else if (options.Brief)
        {
            session.WriteDifference($"Files {session.Shown(0, old.Name)} and {session.Shown(1, @new.Name)} differ\n");
        }
        else
        {
            session.Differ();
            if (inDirectory)
            {
                session.WriteLine(session.CommandLine(old.Name, @new.Name));
            }

            Write(new DiffFiles(oldLines, newLines, runs, session.Output), old, @new);
        }
    }

    /// <summary>Says that two files are the same, when that is asked for.</summary>
    /// <param name="old">The first file's path.</param>
    /// <param name="new">The second file's path.</param>
    public void ReportIdentical(string old, string @new)
    {
        if (session.Options.ReportIdentical)
        {
            session.WriteLine($"Files {session.Shown(0, old)} and {session.Shown(1, @new)} are identical\n");
        }
    }

    private void Write(DiffFiles files, DiffInput old, DiffInput @new)
    {
        if (session.Options.Context is not { } lines)
        {
            NormalFormat.Write(files);
            return;
        }

        files.Output.Write($"--- {Header(0, old)}\n");
        files.Output.Write($"+++ {Header(1, @new)}\n");
        UnifiedFormat.Write(files, lines);
    }

    // A label stands for the name and the time.
    private string Header(int side, DiffInput file) => side < session.Options.Labels.Count
        ? session.Options.Labels[side]
        : $"{session.Names.InHeader(file.Name)}\t{timestamps.Format(file.Modified)}";

    // datedAtEpoch: the pinned Windows build dates the second operand at the epoch too when the first is not there.
    private DiffInput? TryOpen(DiffSide side, bool datedAtEpoch = false)
    {
        if (side.Absent)
        {
            return new DiffInput(side.Path, Stream.Null, DateTime.UnixEpoch);
        }

        if (side.Path == StandardInput)
        {
            return new DiffInput(side.Path, StandardInputBytes(), Now());
        }

        // The pinned Windows build has /dev/null, and Git Bash turns it into nul for a program such as snip.
        if (windows && IsNullDevice(side.Path))
        {
            return new DiffInput(side.Path, Stream.Null, Now());
        }

        try
        {
            (Stream opened, DateTime modified) = session.FileSystem.Open(side.Path);
            return new DiffInput(side.Path, session.Calls.Own(opened), datedAtEpoch ? DateTime.UnixEpoch : modified) { OwnsContent = true };
        }
        catch (Exception exception) when (DiffSession.ReasonFor(exception) is { } reason)
        {
            session.ComplainAbout(side.Path, reason);
            return null;
        }
    }

    /// <summary>Tells whether a path is one the Windows build reads as empty.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for <c>/dev/null</c> and <c>nul</c>.</returns>
    public static bool IsNullDevice(string path) => path == "/dev/null" || path.Equals("nul", StringComparison.OrdinalIgnoreCase);

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;

    // The host's own standard input as bytes; a caller's reader gives text.
    private Stream StandardInputBytes()
    {
        TextReader watched = session.Calls.Watch(input);
        return watched is StreamReader reader ? reader.BaseStream : new MemoryStream(Encoding.UTF8.GetBytes(watched.ReadToEnd()));
    }
}
