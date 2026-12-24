using Snip.Command.Abstractions;
using Snip.Miller.Records;
using Snip.Miller.VerbWiring;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// <c>snip data</c>: transform records in CSV, TSV, JSON and other formats. Ported from Miller (https://github.com/johnkerl/miller):
/// mlr 6.24.0's main flags, its <c>then</c> chain of the ported verbs, files or standard input, its output bytes and exit codes.
/// </summary>
public sealed class MillerCommand : ISnipCommand
{
    /// <summary>What a shell reports for a program that SIGPIPE ended: 128 and the signal's number.</summary>
    private const int EndedByClosedPipe = 141;

    private readonly Func<MillerSystem> systemForOneRun;
    private readonly IReadOnlyDictionary<string, IMillerVerb> portedVerbs;

    /// <summary>Creates the command over the real disk, processes and system clock, and for each run a copy of the process's environment variables (ADR-0282).</summary>
    public MillerCommand()
        : this(MillerSystem.ForOneRun, MillerVerbCatalogue.Ported)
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
        : this(() => system, portedVerbs)
    {
    }

    private MillerCommand(Func<MillerSystem> systemForOneRun, IReadOnlyDictionary<string, IMillerVerb> portedVerbs)
    {
        this.systemForOneRun = systemForOneRun;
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
        MillerSystem system = this.systemForOneRun();
        using MillerFloatOutputFormat floatFormat = MillerFloatOutputFormat.StartRun();
        using MillerErrorReasons errorReasons = MillerErrorReasons.StartRun();
        using MillerRunColours runColours = MillerRunColours.StartRun();
        MillerOutputColours outputColours = new(system.Environment.Get, system.IsProcessOutput(invocation.Output));
        try
        {
            return new MillerRun(system, invocation, this.portedVerbs, new MillerRunSettings(floatFormat, errorReasons, runColours, outputColours)).Run();
        }
        catch (OutputReaderGoneException)
        {
            // MillerRun answers for records; this is for help, whose failed writes mlr ignores on Windows.
            return system.Platform.StartsWith("windows/", StringComparison.Ordinal) ? SnipExitCodes.Success : EndedByClosedPipe;
        }
        finally
        {
            system.Processes.EndCommands(invocation.Cancellation);
        }
    }
}
