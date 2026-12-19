using Snip.Bat.Options;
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
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        BatOptionsParseResult parsed = BatOptionsParser.Parse(ProgramName, invocation.Arguments, system.ReadVariable, system.ReadTextFile, system.DefaultConfigDirectory);
        if (parsed.ErrorMessage is not null)
        {
            invocation.Error.Write(parsed.ErrorMessage);
            return parsed.ExitCode;
        }

        if (parsed.Options is null)
        {
            invocation.Error.Write(new BatNotYetPortedException("the cache subcommand").Message);
            return BatNotYetPortedException.ExitCode;
        }

        return new BatRun(system, invocation).Run(parsed.Options);
    }
}
