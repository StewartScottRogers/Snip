using Snip.Command.Abstractions;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// <c>snip data</c>: transform records in CSV, TSV, JSON and other formats. Ported from Miller (https://github.com/johnkerl/miller):
/// mlr 6.24.0's main flags, its <c>then</c> chain of the ported verbs, files or standard input, its output bytes and exit codes.
/// </summary>
public sealed class MillerCommand : ISnipCommand
{
    private readonly MillerSystem system;
    private readonly IReadOnlyDictionary<string, IMillerVerb> portedVerbs;

    /// <summary>Creates the command over the process's environment, the real disk, real processes and the system clock.</summary>
    public MillerCommand()
        : this(MillerSystem.ForThisProcess())
    {
    }

    /// <summary>Creates the command over the given surroundings.</summary>
    /// <param name="system">The environment, files, processes, time zones and clock Miller reads.</param>
    internal MillerCommand(MillerSystem system)
        : this(system, MillerVerbCatalogue.Ported)
    {
    }

    /// <summary>Creates the command over the given surroundings and verbs, so that a test can leave a verb out or add one.</summary>
    /// <param name="system">The environment, files, processes, time zones and clock Miller reads.</param>
    /// <param name="portedVerbs">The verbs snip has ported, by name.</param>
    internal MillerCommand(MillerSystem system, IReadOnlyDictionary<string, IMillerVerb> portedVerbs)
    {
        this.system = system;
        this.portedVerbs = portedVerbs;
    }

    /// <inheritdoc/>
    public string Name => "data";

    /// <inheritdoc/>
    public string Summary => "Transform records in CSV, TSV, JSON and other formats";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("Miller", new Uri("https://github.com/johnkerl/miller"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => MillerAiHelp.Text(this.portedVerbs.Keys);

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return new MillerRun(this.system, invocation, this.portedVerbs).Run();
    }
}
