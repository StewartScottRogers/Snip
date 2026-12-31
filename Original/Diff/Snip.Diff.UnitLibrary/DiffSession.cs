using System.Text;
using Snip.Cancellation;

namespace Snip.Diff;

/// <summary>
/// One run's options, streams and exit status, shared by what compares files and what walks directories. Results are held and
/// passed on in order; before a complaint is written, what is held goes first.
/// </summary>
internal sealed class DiffSession(
    DiffOptions options,
    IDiffFileSystem fileSystem,
    DiffNames names,
    CancellableCalls calls,
    TextWriter output,
    TextWriter error)
{
    private const string NoSuchFile = "No such file or directory";

    private static readonly (Type Kind, string Words)[] Reasons =
    [
        (typeof(FileNotFoundException), NoSuchFile),
        (typeof(DirectoryNotFoundException), NoSuchFile),
        (typeof(ArgumentException), NoSuchFile),
        (typeof(NotSupportedException), NoSuchFile),
        (typeof(UnauthorizedAccessException), "Permission denied"),
        (typeof(PathTooLongException), "File name too long"),
        (typeof(IOException), "Input/output error"),
    ];

    private readonly HashSet<string> complaints = [];

    /// <summary>Lets the next comparison of <c>--from-file</c> or <c>--to-file</c> complain again of what one before it did.</summary>
    public void ForgetComplaints() => complaints.Clear();

    public DiffOptions Options => options;

    /// <summary>Gets the disk as the run sees it: under <c>--no-dereference</c> a link is itself.</summary>
    public IDiffFileSystem FileSystem { get; } = options.NoDereference ? new UnfollowedDiffFileSystem(fileSystem) : fileSystem;

    /// <summary>Gets the disk with every link followed.</summary>
    public IDiffFileSystem FollowingFileSystem => fileSystem;

    /// <summary>Gets the program <c>-l</c> paginates with.</summary>
    public IDiffPager Pager { get; init; } = new PrPager();

    /// <summary>A page of <c>pr</c>'s for one comparison.</summary>
    /// <param name="title">The heading of its pages.</param>
    /// <param name="windows">Whether to answer as the Windows build does.</param>
    /// <returns>The page, which starts nothing until it has something.</returns>
    public DiffPage NewPage(string title, bool windows) =>
        new(Pager, title, windows, Output.Deliver, text => error.Write(text), calls.Cancellation);

    public DiffNames Names => names;

    public CancellableCalls Calls => calls;

    public CancellationToken Cancellation => calls.Cancellation;

    public DiffByteOutput Output { get; } = new(output, calls.Cancellation);

    /// <summary>Gets the exit code so far: 0 the same, 1 different, 2 trouble.</summary>
    public int Status { get; private set; }

    /// <summary>Gets the run's colouring.</summary>
    public DiffColouring Colouring { get; init; } = new(coloured: false, text: null);

    /// <summary>Gets what the run's formats may still pad.</summary>
    public PaddingBudget Padding { get; private set; } = new(null);

    /// <summary>Sets the most columns the formats may pad to, which counts only while the results are held in memory.</summary>
    public long MostPaddingHeld
    {
        init => Padding = new(Output.IsHeldInMemory ? value : null);
    }

    /// <summary>Writes a warning, which leaves the exit code as it is.</summary>
    /// <param name="line">The line, with its newline.</param>
    public void Warn(string line)
    {
        Output.Flush();
        error.Write(line);
    }

    /// <summary>The words for why something cannot be read, or <see langword="null"/> for a failure that is not the system's.</summary>
    /// <param name="failure">What was thrown.</param>
    /// <returns>strerror's words, never .NET's message.</returns>
    public static string? ReasonFor(Exception failure) =>
        Array.Find(Reasons, reason => reason.Kind.IsInstanceOfType(failure)).Words;

    /// <summary>Notes that something differs.</summary>
    public void Differ() => Status = Math.Max(Status, 1);

    /// <summary>Writes a line of results that says two things differ.</summary>
    /// <param name="line">The line, with its newline.</param>
    public void WriteDifference(string line)
    {
        Differ();
        WriteLine(line);
    }

    /// <summary>Writes a line of results.</summary>
    /// <param name="line">The line, with its newline.</param>
    public void WriteLine(string line)
    {
        Output.Write(line);
        Output.EndLine();
    }

    /// <summary>
    /// Opens a file to read it. Opening a pipe that nothing writes to waits, so it is a call a cancelled run stops waiting for.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>Its contents, which the caller closes, and the time they were last written.</returns>
    public (Stream Content, DateTime ModifiedUtc) Open(string path)
    {
        // Held in a DiffInput, which closes the file if it is opened after the run has stopped waiting for it.
        DiffInput opened = calls.Call(() =>
        {
            (Stream content, DateTime modified) = FileSystem.Open(path);
            return new DiffInput(path, content, modified) { OwnsContent = true };
        });
        return (calls.Own(opened.Content), opened.Modified);
    }

    /// <summary>Writes a complaint, once, and makes the exit code 2.</summary>
    /// <param name="line">The line, with its newline.</param>
    public void Complain(string line)
    {
        if (complaints.Add(line))
        {
            ComplainEachTime(line);
        }
    }

    /// <summary>Writes a complaint, also one written before, and makes the exit code 2.</summary>
    /// <param name="line">The line, with its newline.</param>
    public void ComplainEachTime(string line)
    {
        Status = 2;
        Output.Flush();
        error.Write(line);
    }

    /// <summary>Complains that a path cannot be read.</summary>
    /// <param name="path">The path.</param>
    /// <param name="reason">Why.</param>
    public void ComplainAbout(string path, string reason) => Complain($"diff: {names.InMessage(path)}: {reason}\n");

    /// <summary>The name a message shows for a side: its label, or its path.</summary>
    /// <param name="side">0 for the first file, 1 for the second.</param>
    /// <param name="path">The path.</param>
    /// <returns>The name.</returns>
    public string Shown(int side, string path) => side < options.Labels.Count ? options.Labels[side] : names.InMessage(path);

    /// <summary>The line that heads a difference found in a directory: the command that would show it alone.</summary>
    /// <param name="old">The first file's name.</param>
    /// <param name="new">The second file's name.</param>
    /// <returns>The line.</returns>
    public string CommandLine(string old, string @new)
    {
        StringBuilder line = new("diff");
        foreach (string word in options.Written)
        {
            line.Append(' ').Append(names.InMessage(word));
        }

        string first = options.Labels.Count > 0 ? options.Labels[0] : old;
        string second = options.Labels.Count > 1 ? options.Labels[1] : @new;
        return line.Append(' ').Append(names.InHeader(first)).Append(' ').Append(names.InHeader(second)).Append('\n').ToString();
    }
}
