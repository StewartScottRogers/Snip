using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>
/// The <c>ls</c> command fd 10.5.2 runs for <c>-l</c>/<c>--list-details</c>, once per batch of results: GNU <c>ls -l -h -d</c> with
/// <c>--color=always</c> or <c>--color=never</c>, and on macOS <c>gls</c> the same way, or without it macOS' own <c>ls -l -h -d</c>, with
/// <c>-G</c> for colour. Unlike fd, the program is only ever taken from a directory given in full, never from the current or the
/// searched one, whatever <c>PATH</c> says (ADR-0505).
/// </summary>
public sealed class FdListCommand
{
    private readonly string? program;
    private readonly FdCommandOutcome? failure;

    private FdListCommand(FdCommandTemplate template, string? program, FdCommandOutcome? failure)
    {
        Template = template;
        this.program = program;
        this.failure = failure;
    }

    /// <summary>The command as fd builds it, with the results as its last arguments.</summary>
    public FdCommandTemplate Template { get; }

    /// <summary>Whether a program to run was found.</summary>
    public bool IsFound => program is not null;

    /// <summary>Chooses the command and finds its program. Starts nothing.</summary>
    /// <param name="files">The system to search.</param>
    /// <param name="isMacOs">Whether to choose as fd for macOS does.</param>
    /// <param name="isColoured">Whether fd colours its output.</param>
    /// <returns>The command, found or not.</returns>
    public static FdListCommand For(ProgramFileSystem files, bool isMacOs, bool isColoured)
    {
        ArgumentNullException.ThrowIfNull(files);
        ProgramFileSystem fullPathsOnly = files with { Look = path => files.IsFullPath(path) ? files.Look(path) : ProgramFileKind.Missing };
        FdProgramSearch search = new(fullPathsOnly);
        bool hasGls = isMacOs && search.Find("gls").Path is not null;
        string name = hasGls ? "gls" : "ls";
        FdProgramLookup lookup = search.Find(name);
        // The name itself, which the program then sees as its own, only where no directory of PATH depends on the current one.
        string? program = lookup.Path is string found && !SearchesFullPathsOnly(files) ? found : lookup.Path is null ? null : name;
        return new FdListCommand(FdCommandTemplate.ForBatch(CommandLine(name, isGnu: !isMacOs || hasGls, isColoured)), program, lookup.Failure);
    }

    // GNU ls is told either way; macOS' own ls colours only when asked.
    private static List<string> CommandLine(string name, bool isGnu, bool isColoured)
    {
        List<string> commandLine = [name, "-l", "-h", "-d"];
        if (isGnu)
        {
            commandLine.Add(isColoured ? "--color=always" : "--color=never");
        }
        else if (isColoured)
        {
            commandLine.Add("-G");
        }

        return commandLine;
    }

    /// <summary>Makes a launcher for <see cref="Template"/> that starts the program found and no other.</summary>
    /// <param name="launcher">Starts the command.</param>
    /// <returns>The launcher, which reports why fd starts nothing when no program was found.</returns>
    public IFdCommandLauncher Through(IFdCommandLauncher launcher)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        return new FoundProgramLauncher(launcher, program, failure);
    }

    private static bool SearchesFullPathsOnly(ProgramFileSystem files) =>
        files.ReadVariable("PATH") is not string searchPath
        || SearchPath.Split(searchPath, files.IsWindows).Where(directory => !files.IsWindows || directory.Length > 0).All(files.IsFullPath);

    private sealed class FoundProgramLauncher(IFdCommandLauncher launcher, string? program, FdCommandOutcome? failure) : IFdCommandLauncher
    {
        public Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken) => program is null
            ? Task.FromResult(failure!)
            : launcher.LaunchAsync([program, .. commandLine.Skip(1)], cancellationToken);
    }
}
