using System.Text;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>Compares two files and writes how they differ.</summary>
/// <param name="session">The run.</param>
/// <param name="content">Reads what the files hold.</param>
/// <param name="clock">Dates what has no file time: standard input, and the Windows build's <c>/dev/null</c>.</param>
/// <param name="input">Standard input.</param>
/// <param name="timestamps">Formats a header's time.</param>
/// <param name="windows">Whether to answer as the Windows build does.</param>
internal sealed class FileComparison(
    DiffSession session,
    DiffContent content,
    TimeProvider clock,
    TextReader input,
    DiffTimestamps timestamps,
    bool windows)
{
    private const string StandardInput = "-";

    // Whether a comparison has had standard input as an operand, which only --from-file and --to-file can do again.
    private bool inputTaken;

    /// <summary>Compares two files, reporting each that cannot be opened.</summary>
    /// <param name="old">The first file.</param>
    /// <param name="new">The second file.</param>
    /// <param name="inDirectory">Whether they were found in directories, so that a difference is headed by a command line.</param>
    public void Compare(DiffSide old, DiffSide @new, bool inDirectory)
    {
        using DiffInput? first = TryOpenFirst(old);
        using DiffInput? second = TryOpenSecond(old, @new, old.Absent && !inDirectory);
        inputTaken |= old.Path == StandardInput || @new.Path == StandardInput;
        if (first is not null && second is not null)
        {
            CompareOpened(first, second, inDirectory);
        }
    }

    // diff closes standard input after the comparison that has it, so as a first file it cannot be read again.
    private DiffInput? TryOpenFirst(DiffSide old)
    {
        if (inputTaken && old.Path == StandardInput)
        {
            session.ComplainAbout(StandardInput, "Bad file descriptor");
            return null;
        }

        return TryOpen(old);
    }

    // As a second file it can: the first file is then opened on the descriptor that was standard input's, so diff compares
    // that file with itself under the name -.
    private DiffInput? TryOpenSecond(DiffSide old, DiffSide @new, bool datedAtEpoch) =>
        inputTaken && @new.Path == StandardInput
            ? TryOpen(old, shownAs: StandardInput)
            : TryOpen(@new, datedAtEpoch);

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
        if (binary || (options.Brief && !options.IgnoresSomething && !ReadsLinesAsText(options)))
        {
            CompareBytes(old, @new);
            return;
        }

        CompareLines(old, @new, inDirectory);
    }

    // -y writes files that are the same too, unless their common lines are left out, and so do the group formats.
    private static bool WritesCommonLines(DiffOptions options) => !options.Brief && ShowsCommonLines(options);

    private static bool ShowsCommonLines(DiffOptions options) =>
        options.Format == DiffFormat.Grouped || options is { Format: DiffFormat.SideBySide, Columns.SuppressCommonLines: false };

    /// <summary>
    /// Compares a file with itself, which diff does not read unless the lines both sides have are written; it is then read once,
    /// so that standard input serves as both.
    /// </summary>
    /// <param name="path">The file.</param>
    public void CompareWithItself(string path)
    {
        if (WritesCommonLines(session.Options))
        {
            using DiffInput? input = TryOpen(new DiffSide(path));
            if (input is null)
            {
                return;
            }

            WriteWithItself(input);
        }

        ReportIdentical(path, path);
    }

    private void WriteWithItself(DiffInput input)
    {
        try
        {
            if (session.Options.Text || !content.IsBinary(input))
            {
                LineSet lines = content.ReadLines(input, session.Options.StripTrailingCr);
                ReportDifference(input, input, inDirectory: false, lines, lines, [], differ: false);
            }
        }
        catch (DiffTroubleException trouble)
        {
            session.Complain(trouble.Message);
        }
    }

    private static bool IsForEd(DiffOptions options) => options.Format is DiffFormat.Ed or DiffFormat.ForwardEd;

    // The pinned Windows build reads text, so to it -q with a script to be written means reading the lines.
    private bool ReadsLinesAsText(DiffOptions options) => windows && !options.Binary && IsForEd(options);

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
        IReadOnlyList<ChangedRun> runs = ChangedRuns(oldLines, newLines);
        bool differ = runs.Any(run => !run.Ignorable);
        if (differ || WritesCommonLines(options))
        {
            ReportDifference(old, @new, inDirectory, oldLines, newLines, runs, differ);
        }

        // ed reads whole lines, so diff says of each file that does not end with one, and then the files are not called the same.
        bool complained = IsForEd(options) && ComplainOfIncompleteLines(old, oldLines, @new, newLines);

        ReportIdenticalUnless(differ || complained, old.Name, @new.Name);
    }

    private void ReportIdenticalUnless(bool otherwise, string old, string @new)
    {
        if (!otherwise)
        {
            ReportIdentical(old, @new);
        }
    }

    private IReadOnlyList<ChangedRun> ChangedRuns(LineSet old, LineSet @new)
    {
        DiffOptions options = session.Options;
        LineIgnore ignore = IsForEd(options)
            ? options.Ignore | LineIgnore.MissingNewline
            : options.Ignore;
        LineKey key = new(ignore, session.Names.IsUtf8Locale, options.Style.TabSize);
        IReadOnlyList<ChangedRun> runs =
            LineComparison.Compare(old, @new, options.Horizon, key, session.Cancellation, options.Minimal);
        IgnorableLines ignorable = new(options.IgnoreBlankLines, key, options.IgnorePatterns);
        return ignorable.Mark(runs, old, @new, session.Cancellation);
    }

    private void ReportDifference(
        DiffInput old,
        DiffInput @new,
        bool inDirectory,
        LineSet oldLines,
        LineSet newLines,
        IReadOnlyList<ChangedRun> runs,
        bool differ)
    {
        if (session.Options.Brief)
        {
            session.WriteDifference($"Files {session.Shown(0, old.Name)} and {session.Shown(1, @new.Name)} differ\n");
            return;
        }

        if (differ)
        {
            session.Differ();
        }

        // Through pr the command line heads the pages instead.
        if (inDirectory && !session.Options.Paginate)
        {
            session.WriteLine(session.CommandLine(old.Name, @new.Name));
        }

        DiffPaint paint = session.Colouring.Next(session.Output, session.Warn);
        LineWriter lines = new(session.Output, session.Options.Style, session.Names.IsUtf8Locale, windows) { Paint = paint };
        WriteOrPaginate(new DiffFiles(oldLines, newLines, runs, session.Output, lines, paint), old, @new, differ);
    }

    private void WriteOrPaginate(DiffFiles files, DiffInput old, DiffInput @new, bool differ)
    {
        if (!session.Options.Paginate)
        {
            Write(files, old, @new);
            return;
        }

        // Measured: pr runs for files that differ and for both files side by side even with nothing to write, else only for output.
        WritePaginated(files, old, @new, startEmpty: differ || IsSideBySideWithCommonLines(session.Options));
    }

    private static bool IsSideBySideWithCommonLines(DiffOptions options) =>
        options is { Format: DiffFormat.SideBySide, Columns.SuppressCommonLines: false };

    private void WritePaginated(DiffFiles files, DiffInput old, DiffInput @new, bool startEmpty)
    {
        using DiffPage page = session.NewPage(session.CommandLine(old.Name, @new.Name)[..^1], windows);
        session.Output.EnterPage(page);
        try
        {
            Write(files, old, @new);
            session.Output.FinishPage(startEmpty);
        }
        finally
        {
            session.Output.LeavePage();
        }
    }

    // Both files are complained of, not only the first.
    private bool ComplainOfIncompleteLines(DiffInput old, LineSet oldLines, DiffInput @new, LineSet newLines) =>
        ComplainOfAnIncompleteLine(0, old, oldLines) | ComplainOfAnIncompleteLine(1, @new, newLines);

    private bool ComplainOfAnIncompleteLine(int side, DiffInput file, LineSet lines)
    {
        if (lines.Count == 0 || lines.EndsWithNewline(lines.Count - 1))
        {
            return false;
        }

        // The pinned diff ends this message with an empty line, and writes it again for a second file of the same label.
        session.ComplainEachTime($"diff: {session.Shown(side, file.Name)}: No newline at end of file\n\n");
        return true;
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
        switch (session.Options.Format)
        {
            case DiffFormat.Context:
                WriteHeaders(files, "***", old, "---", @new, timestamps.FormatContext);
                ContextFormat.Write(files, session.Options.Context, Headings(files));
                break;
            case DiffFormat.Unified:
                WriteHeaders(files, "---", old, "+++", @new, timestamps.Format);
                UnifiedFormat.Write(files, session.Options.Context, Headings(files));
                break;
            default:
                WriteWithoutHeaders(files);
                break;
        }
    }

    private void WriteWithoutHeaders(DiffFiles files)
    {
        switch (session.Options.Format)
        {
            case DiffFormat.Ed:
                ScriptFormats.WriteEd(files);
                break;
            case DiffFormat.ForwardEd:
                ScriptFormats.WriteForwardEd(files);
                break;
            case DiffFormat.Rcs:
                ScriptFormats.WriteRcs(files);
                break;
            case DiffFormat.SideBySide:
                SideBySideFormat.Write(files, session.Options.Style, session.Options.Columns);
                break;
            case DiffFormat.Grouped:
                GroupFormats.Write(files, session.Options.Formats!, session.Padding, session.Cancellation);
                break;
            default:
                NormalFormat.Write(files);
                break;
        }
    }

    private HunkHeadings Headings(DiffFiles files) => new(files.Old, session.Options.HeadingPatterns, session.Cancellation);

    private void WriteHeaders(
        DiffFiles files,
        string oldMark,
        DiffInput old,
        string newMark,
        DiffInput @new,
        Func<DateTime, string> time)
    {
        files.Paint.Write(DiffColour.Header, $"{oldMark} {Header(0, old, time)}");
        files.Output.Write("\n");
        files.Paint.Write(DiffColour.Header, $"{newMark} {Header(1, @new, time)}");
        files.Output.Write("\n");
    }

    // A label stands for the name and the time.
    private string Header(int side, DiffInput file, Func<DateTime, string> time) => side < session.Options.Labels.Count
        ? session.Options.Labels[side]
        : $"{session.Names.InHeader(file.Name)}\t{time(file.Modified)}";

    // datedAtEpoch: diff dates the second operand at the epoch too when the first operand is not there.
    private DiffInput? TryOpen(DiffSide side, bool datedAtEpoch = false, string? shownAs = null)
    {
        string name = shownAs ?? side.Path;
        return WithNoFileToOpen(side, name) ?? TryOpenFile(side.Path, name, datedAtEpoch);
    }

    // A side that is read from no file of its own; null for one that is.
    private DiffInput? WithNoFileToOpen(DiffSide side, string name)
    {
        if (side.Absent)
        {
            return new DiffInput(name, Stream.Null, DateTime.UnixEpoch);
        }

        if (side.Path == StandardInput)
        {
            return new DiffInput(name, StandardInputBytes(), Now());
        }

        // The pinned Windows build has /dev/null, and Git Bash turns it into nul for a program such as snip.
        return windows && IsNullDevice(side.Path) ? new DiffInput(name, Stream.Null, Now()) : null;
    }

    private DiffInput? TryOpenFile(string path, string name, bool datedAtEpoch)
    {
        try
        {
            (Stream opened, DateTime modified) = session.Open(path);
            return new DiffInput(name, opened, datedAtEpoch ? DateTime.UnixEpoch : modified) { OwnsContent = true };
        }
        catch (Exception exception) when (DiffSession.ReasonFor(exception) is { } reason)
        {
            session.ComplainAbout(path, RunsPastAFile(path) ? "Not a directory" : reason);
            return null;
        }
    }

    // Whether a path goes on past a file, as a/b does when a is one; .NET's exceptions do not say so.
    private bool RunsPastAFile(string path) =>
        Enumerable.Range(0, path.Length).Any(at => at > 0 && IsSeparator(path[at]) && IsAFile(path[..at]));

    private bool IsSeparator(char character) => character == '/' || (windows && character == '\\');

    private bool IsAFile(string path) =>
        session.FollowingFileSystem.Exists(path) && !session.FollowingFileSystem.IsDirectory(path);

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
