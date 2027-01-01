using System.Text;
using System.Text.RegularExpressions;
using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// <c>snip diff</c>: compare files or directories and write their differences in GNU diff's formats. An independent implementation from
/// GNU diffutils' manual, published algorithms and the behaviour of the pinned binary; none of diffutils' source was read (ADR-0590).
/// It writes no file; <c>-l</c> starts <c>pr</c>.
/// </summary>
public sealed class DiffCommand : ISnipCommand
{
    private const int Same = 0;
    private const int Different = 1;
    private const int Trouble = 2;

    /// <summary>Initializes a new instance of the <see cref="DiffCommand"/> class on the real disk.</summary>
    public DiffCommand()
        : this(new DiskDiffFileSystem())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiffCommand"/> class on the given file system.</summary>
    /// <param name="fileSystem">Where the operands are looked at and read.</param>
    internal DiffCommand(IDiffFileSystem fileSystem) => FileSystem = fileSystem;

    /// <inheritdoc/>
    public string Name => "diff";

    /// <inheritdoc/>
    public string Summary => "Compare files and folders line by line";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("diff", new Uri("https://www.gnu.org/software/diffutils/"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => DiffAiHelp.Text;

    /// <summary>Whether the run is on Windows, where the pinned diff's answers differ (ADR-0591).</summary>
    internal bool IsWindows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Reads an environment variable: the time zone and the locale.</summary>
    internal Func<string, string?> ReadVariable { get; init; } = Environment.GetEnvironmentVariable;

    /// <summary>The clock that dates what has no file time, and the local time zone.</summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>Whether a run's standard output is a terminal, which <c>--color=auto</c> asks.</summary>
    internal Func<TextWriter, bool> IsTerminal { get; init; } =
        output => IsConsoleTerminal(output, Console.Out, Console.IsOutputRedirected);

    /// <summary>The most columns the formats of a run may pad to when its output is held in memory.</summary>
    internal long MostPaddingHeld { get; init; } = 100_000_000;

    /// <summary>The most bytes of one text file, and the most lines, that are compared.</summary>
    internal (int Bytes, int Lines) Limits { get; init; } = (1 << 30, 50_000_000);

    /// <summary>The program <c>-l</c> paginates with.</summary>
    internal IDiffPager Pager { get; init; } = new PrPager();

    private IDiffFileSystem FileSystem { get; }

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        DiffOptions options;
        try
        {
            options = new DiffOptionParser(IsWindows, new DiffNames(ReadVariable)).Parse(invocation.Arguments);
        }
        catch (DiffTroubleException trouble)
        {
            invocation.Error.Write(trouble.Message);
            return Trouble;
        }

        if (options.Answer is { } answer)
        {
            invocation.Output.Write(answer);
            return Same;
        }

        try
        {
            return CompareOperands(options, invocation);
        }
        catch (DiffFatalException fatal)
        {
            invocation.Error.Write(fatal.Message);
            return Trouble;
        }
        catch (OutOfMemoryException)
        {
            invocation.Error.Write("diff: memory exhausted\n");
            return Trouble;
        }
        catch (RegexMatchTimeoutException)
        {
            invocation.Error.Write("diff: regular expression takes too long\n");
            return Trouble;
        }
    }

    private int CompareOperands(DiffOptions options, SnipInvocation invocation)
    {
        // A cancelled run stops at its next read (ADR-0587).
        using CancellableCalls calls = new(invocation.Cancellation);
        DiffNames names = new(ReadVariable);
        DiffSession session = new(options, FileSystem, names, calls, invocation.Output, invocation.Error)
        {
            Colouring = new DiffColouring(IsColoured(options, invocation.Output), options.Palette),
            MostPaddingHeld = MostPaddingHeld,
            Pager = Pager,
        };
        DiffContent content = new(IsWindows ? 65536 : 4096, Limits, names, invocation.Cancellation);
        DiffTimestamps timestamps = new(ReadVariable, Clock.LocalTimeZone);
        FileComparison files = new(session, content, Clock, invocation.Input, timestamps, IsWindows);
        if (ExcludePatterns(session, content, invocation.Input) is { } patterns)
        {
            ExcludedNames excluded = new(patterns, names.IsUtf8Locale);
            DirectoryComparison directories = new(session, files, excluded, IsWindows);
            CompareEach(session, new DiffOperands(session, files, directories, IsWindows));
        }

        session.Output.Flush();
        return session.Status;
    }

    /// <summary>Whether <paramref name="output"/> is the console's own standard output and that is not redirected.</summary>
    /// <param name="output">The run's standard output.</param>
    /// <param name="consoleOutput">The process's console writer.</param>
    /// <param name="consoleIsRedirected">Whether the process's stream is redirected.</param>
    internal static bool IsConsoleTerminal(TextWriter output, TextWriter consoleOutput, bool consoleIsRedirected) =>
        ReferenceEquals(output, consoleOutput) && !consoleIsRedirected;

    // As the pinned diff: auto colours a terminal unless TERM is dumb, and never what goes through pr.
    private bool IsColoured(DiffOptions options, TextWriter output) => options.Colour switch
    {
        DiffColourChoice.Always => true,
        DiffColourChoice.Auto => !options.Paginate && IsTerminal(output) && ReadVariable("TERM") != "dumb",
        _ => false,
    };

    // --from-file and --to-file compare one file with every operand, each comparison complaining for itself.
    private static void CompareEach(DiffSession session, DiffOperands comparison)
    {
        DiffOptions options = session.Options;
        if (options.FromFile is null && options.ToFile is null)
        {
            comparison.Compare(options.Operands[0], options.Operands[1]);
            return;
        }

        foreach (string operand in options.Operands)
        {
            session.ForgetComplaints();
            comparison.Compare(options.FromFile ?? operand, options.ToFile ?? operand);
        }
    }

    // The patterns of -x and of the files -X names; null when such a file cannot be read, which is complained of.
    private List<ExcludePattern>? ExcludePatterns(DiffSession session, DiffContent content, TextReader input)
    {
        List<ExcludePattern> patterns = [.. session.Options.Excludes];
        foreach ((string path, bool ignoreCase) in session.Options.ExcludeFiles)
        {
            try
            {
                if (session.FollowingFileSystem.IsDirectory(path))
                {
                    session.ComplainAbout(path, "Is a directory");
                    return null;
                }

                patterns.AddRange(PatternLines(session, content, path, input, IsWindows).Select(line => new ExcludePattern(line, ignoreCase)));
            }
            catch (DiffTroubleException trouble)
            {
                session.Complain(trouble.Message);
                return null;
            }
            catch (Exception exception) when (DiffSession.ReasonFor(exception) is { } reason)
            {
                session.ComplainAbout(path, reason);
                return null;
            }
        }

        return patterns;
    }

    // A pattern a line. The pinned Windows build reads the file as text, which takes the CR of a CR and newline.
    private static IEnumerable<string> PatternLines(DiffSession session, DiffContent content, string path, TextReader input, bool windows)
    {
        using Stream stream = path == "-"
            ? new MemoryStream(Encoding.UTF8.GetBytes(session.Calls.Watch(input).ReadToEnd()))
            : session.Open(path).Content;
        LineSet lines = content.ReadLines(new DiffInput(path, stream, DateTime.UnixEpoch), stripTrailingCr: windows);
        Encoding encoding = session.Names.IsUtf8Locale ? Encoding.UTF8 : Encoding.Latin1;
        return [.. Enumerable.Range(0, lines.Count).Select(index => encoding.GetString(lines[index].Span).TrimEnd('\n'))];
    }
}
