using Snip.Command.Abstractions;
using Snip.Fd.Help;
using Snip.Fd.Options;
using Snip.StandardStreams;
using Snip.UnixPaths;
using Snip.UserSettings;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c>: find files and directories by name, type, size and time, honouring ignore files. Ported from fd (https://github.com/sharkdp/fd).
/// </summary>
public sealed class FdCommand : ISnipCommand
{
    private const int UsageErrorExitCode = 2;
    private const string InvalidUtf8Error =
        "error: invalid UTF-8 was detected in one or more arguments\n\nUsage: fd [OPTIONS] [pattern] [path]...\n\nFor more information, try '--help'.\n";

    private readonly FdSearch search;
    private readonly Func<string> currentDirectory;
    private readonly FdInformationTexts informationTexts;

    /// <summary>Creates the command over the real disk and the process's working directory.</summary>
    public FdCommand()
        : this(new FdSearch(FdPathFiles.WalkedDisk, FdPathFiles.IgnoreFiles, FdGlobalIgnoreFiles.ForCurrentUser, FdEntryInspector.ForCurrentPlatform, TimeProvider.System), PathFiles.WorkingDirectory)
    {
    }

    /// <summary>Creates the command over the given search and working directory, with help for the process's own environment and console.</summary>
    /// <param name="search">Runs a parsed search.</param>
    /// <param name="currentDirectory">Reads the working directory relative search paths start from.</param>
    internal FdCommand(FdSearch search, Func<string> currentDirectory)
        : this(
            search,
            currentDirectory,
            new FdInformationTexts(ProgramName, !OperatingSystem.IsWindows(), UserSettingsGate.ReadVariable, FdSearch.StandardOutputIsTerminal, StandardStreamsTerminalWidth.Read))
    {
    }

    /// <summary>Creates the command over the given search, working directory and texts.</summary>
    /// <param name="search">Runs a parsed search.</param>
    /// <param name="currentDirectory">Reads the working directory relative search paths start from.</param>
    /// <param name="informationTexts">Gives the help and the version.</param>
    internal FdCommand(FdSearch search, Func<string> currentDirectory, FdInformationTexts informationTexts)
    {
        this.search = search;
        this.currentDirectory = currentDirectory;
        this.informationTexts = informationTexts;
    }

    /// <summary>Reads a run's arguments again with each byte that is not UTF-8 kept, or gives them back as they are (ADR-0423).</summary>
    internal Func<IReadOnlyList<string>, IReadOnlyList<string>> KeepArgumentBytes { get; init; } = ProcessArguments.WithBytesKept;

    /// <inheritdoc/>
    public string Name => "find";

    /// <inheritdoc/>
    public string Summary => "Find files and directories by name, type, size and time, honouring ignore files";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("fd", new Uri("https://github.com/sharkdp/fd"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => FdAiHelp.Text;

    /// <summary>
    /// The program name fd's usage line shows: <c>fd.exe</c> where executables carry <c>.exe</c>, as the
    /// running one does, and <c>fd</c> elsewhere.
    /// </summary>
    internal static string ProgramName => "fd" + Path.GetExtension(Environment.ProcessPath);

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        FdParseResult parsed = FdCommandLineParser.Parse(invocation.Arguments, ProgramName);
        if (parsed.Options is null)
        {
            invocation.Error.Write(parsed.ErrorText);
            return parsed.ExitCode;
        }

        if (WithSearchPathsByTheirBytes(parsed.Options, invocation.Arguments) is not FdOptions options)
        {
            invocation.Error.Write(InvalidUtf8Error);
            return UsageErrorExitCode;
        }

        if (options.Information is FdInformation information)
        {
            return PrintInformation(information, invocation.Output);
        }

        try
        {
            // ISnipCommand.Run is synchronous; the walk runs on its own thread (ADR-0024), so waiting here cannot deadlock.
            return search.RunAsync(options, currentDirectory(), invocation).GetAwaiter().GetResult();
        }
        catch (OutputReaderGoneException)
        {
            return FdSearch.ErrorExitCode; // fd says nothing, on every platform (measured).
        }
    }

    // The search paths and the base directory are opened by their bytes. As in fd, a byte that is not UTF-8 in any other argument gives
    // null: .NET would read it as U+FFFD, so a pattern would find another file, whose name really holds that character (ADR-0454).
    private FdOptions? WithSearchPathsByTheirBytes(FdOptions options, IReadOnlyList<string> arguments)
    {
        IReadOnlyList<string> byBytes = KeepArgumentBytes(arguments);
        if (ReferenceEquals(byBytes, arguments) || FdCommandLineParser.Parse(byBytes, ProgramName).Options is not FdOptions parsed)
        {
            return options;
        }

        IEnumerable<string> paths = parsed.BaseDirectory is string baseDirectory ? parsed.SearchPaths.Append(baseDirectory) : parsed.SearchPaths;
        return CountWithBytes(byBytes) > CountWithBytes(paths)
            ? null
            : options with { SearchPaths = parsed.SearchPaths, BaseDirectory = parsed.BaseDirectory };
    }

    private static int CountWithBytes(IEnumerable<string> texts) => texts.Count(PathBytes.HasByteOutsideUtf8);

    private int PrintInformation(FdInformation information, TextWriter output)
    {
        try
        {
            output.Write(informationTexts.For(information));
        }
        catch (IOException)
        {
            // fd exits 0 without a message when its help cannot be written: the reader has gone or the disk is full (measured on Linux).
        }

        return 0;
    }
}
