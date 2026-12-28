using Snip.Bat.Options;
using Snip.Bat.Wildcards;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>
/// <c>snip view</c>: display files with syntax highlighting and line decorations. Ported from bat (https://github.com/sharkdp/bat).
/// </summary>
public sealed class BatCommand : ISnipCommand
{
    private readonly BatSystem system;

    /// <summary>Creates the command over the process's environment and the real disk.</summary>
    public BatCommand()
        : this(BatSystem.ForThisProcess())
    {
    }

    /// <summary>Creates the command over the given environment.</summary>
    /// <param name="system">The environment, disk and directories bat reads.</param>
    internal BatCommand(BatSystem system)
    {
        this.system = system;
    }

    /// <inheritdoc/>
    public string Name => "view";

    /// <inheritdoc/>
    public string Summary => "Display files with syntax highlighting and line decorations";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("bat", new Uri("https://github.com/sharkdp/bat"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => BatAiHelp.Text;

    /// <summary>
    /// The program name clap's usage lines show: <c>bat.exe</c> where executables carry <c>.exe</c>, as the running
    /// one does, and <c>bat</c> elsewhere.
    /// </summary>
    internal static string ProgramName => "bat" + Path.GetExtension(Environment.ProcessPath);

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled (ADR-0432). What it wrote before stays written.</exception>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        try
        {
            int exitCode = RunToItsEnd(invocation);

            // A pager that cancellation stopped looks to the run like one that has quit.
            invocation.Cancellation.ThrowIfCancellationRequested();
            return exitCode;
        }
        catch (Exception exception) when (invocation.Cancellation.IsCancellationRequested && exception is not OperationCanceledException)
        {
            throw new OperationCanceledException(new OperationCanceledException().Message, exception, invocation.Cancellation);
        }
    }

    // Only the snip executable has a command line: a wildcard given through the .NET API or the MCP server is a name like any other.
    private IReadOnlyList<string> ArgumentsOf(SnipInvocation invocation) => system.Windows && system.IsProcessOutput(invocation.Output)
        ? BatWindowsArguments.Of(invocation.Arguments.Count, system.ReadCommandLine(), system.WildcardFiles)
        : invocation.Arguments;

    private int RunToItsEnd(SnipInvocation invocation)
    {
        BatOptionsParseResult parsed = BatOptionsParser.Parse(ProgramName, ArgumentsOf(invocation), system.ReadVariable, system.ConfigFiles, system.HasCacheSubcommand);
        if (parsed.ErrorMessage is not null)
        {
            invocation.Error.Write(parsed.ErrorMessage);
            return parsed.ExitCode;
        }

        BatRun run = new(system, invocation);
        return parsed.Cache is not null ? run.Run(parsed.Cache) : run.Run(parsed.Options!);
    }
}
