using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>
/// <c>snip disk</c>: analyse disk usage by directory. Ported from gdu (https://github.com/dundee/gdu):
/// gdu 6.0.0's non-interactive mode, its help, version, completion scripts and the completions those scripts ask for.
/// </summary>
public sealed class GduCommand : ISnipCommand
{
    private readonly GduEnvironment environment;

    /// <summary>Creates the command over the real machine: its disk, config files, clock and terminal.</summary>
    public GduCommand()
        : this(GduEnvironment.ForThisMachine())
    {
    }

    /// <summary>Creates the command over the given machine.</summary>
    /// <param name="environment">The seams the command reads the machine through.</param>
    internal GduCommand(GduEnvironment environment) => this.environment = environment;

    /// <inheritdoc/>
    public string Name => "disk";

    /// <inheritdoc/>
    public string Summary => "Analyse disk usage by directory";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("gdu", new Uri("https://github.com/dundee/gdu"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => GduAiHelp.Text;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        GduCommandTarget target = GduCommandFinder.Find(invocation.Arguments);
        return target.Kind switch
        {
            GduCommandKind.Root => new GduDiskRun(this, environment, invocation).Run(target.Arguments),
            GduCommandKind.DynamicCompletion or GduCommandKind.DynamicCompletionWithoutDescriptions =>
                GduDynamicCompletion.Run(target, invocation, environment),
            _ => GduSubcommandRun.Run(target, invocation, environment.ProcessorCount),
        };
    }
}
