using Snip.Command.Abstractions;
using Snip.Fd.Options;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c>: find files and directories by name, type, size and time, honouring ignore files. Ported from fd (https://github.com/sharkdp/fd).
/// </summary>
public sealed class FdCommand : ISnipCommand
{
    private readonly FdSearch search;
    private readonly Func<string> currentDirectory;

    /// <summary>Creates the command over the real disk and the process's working directory.</summary>
    public FdCommand()
        : this(new FdSearch(new DiskWalkFileSystem(), new DiskIgnoreFileSystem(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System), () => Environment.CurrentDirectory)
    {
    }

    /// <summary>Creates the command over the given search and working directory.</summary>
    /// <param name="search">Runs a parsed search.</param>
    /// <param name="currentDirectory">Reads the working directory relative search paths start from.</param>
    internal FdCommand(FdSearch search, Func<string> currentDirectory)
    {
        this.search = search;
        this.currentDirectory = currentDirectory;
    }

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

        // The same text the options parser gives every other option Snip has not ported; BL-048 runs these.
        string? unported = parsed.Options.ExecCommands.Count > 0 ? "--exec"
            : parsed.Options.ExecBatchCommands.Count > 0 ? "--exec-batch"
            : null;
        if (unported is not null)
        {
            invocation.Error.Write($"snip find: option '{unported}' is not yet ported from fd.\n");
            return SnipExitCodes.UsageError;
        }

        // ISnipCommand.Run is synchronous; the walk runs on its own thread (ADR-0024), so waiting here cannot deadlock.
        return search.RunAsync(parsed.Options, currentDirectory(), invocation).GetAwaiter().GetResult();
    }
}
