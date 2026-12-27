using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Miller.Records;
using Snip.Miller.VerbWiring;
using Snip.StandardStreams;
using Snip.UserSettings;

namespace Snip.Miller;

/// <summary>
/// <c>snip data</c>: transform records in CSV, TSV, JSON and other formats. Ported from Miller (https://github.com/johnkerl/miller):
/// mlr 6.24.0's main flags, its <c>then</c> chain of the ported verbs, files or standard input, its output bytes and exit codes.
/// </summary>
public sealed class MillerCommand : ISnipCommand
{
    /// <summary>What a shell reports for a program that SIGPIPE ended: 128 and the signal's number.</summary>
    private const int EndedByClosedPipe = 141;

    /// <summary>The exit code of a Go program that panics.</summary>
    private const int EndedByPanic = 2;

    private readonly Func<CancellableCalls, MillerSystem> systemForOneRun;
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
        : this(_ => system, portedVerbs)
    {
    }

    /// <summary>Creates the command over surroundings of its own for each run, and verbs a test chooses.</summary>
    /// <param name="systemForOneRun">Makes what one run reads and writes, over the calls that its cancellation stops.</param>
    /// <param name="portedVerbs">The verbs snip has ported, by name.</param>
    internal MillerCommand(Func<CancellableCalls, MillerSystem> systemForOneRun, IReadOnlyDictionary<string, IMillerVerb> portedVerbs)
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
    /// <exception cref="OperationCanceledException">
    /// The run was cancelled (ADR-0381). What it wrote before stays written, except that <c>-I</c> leaves the file it was working on as it was.
    /// </exception>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        using CancellableCalls calls = new(invocation.Cancellation);
        try
        {
            int exitCode = this.Run(invocation, calls);

            // What cancellation stopped, such as a command, may look to the run like an end or a failure of its own.
            invocation.Cancellation.ThrowIfCancellationRequested();
            return exitCode;
        }
        catch (Exception exception) when (invocation.Cancellation.IsCancellationRequested && exception is not OperationCanceledException)
        {
            throw new OperationCanceledException(new OperationCanceledException().Message, exception, invocation.Cancellation);
        }
    }

    /// <summary>
    /// Tells whether the arguments are a command line that mlr.exe would expand: on Windows, outside MSYS2, whose shell has done it, and only for
    /// the snip executable. A caller of the .NET API or the MCP server gives arguments, not a command line (ADR-0399).
    /// </summary>
    private static bool ArgumentsAreExpanded(MillerSystem system, TextWriter givenOutput) =>
        IsWindows(system) && string.IsNullOrEmpty(system.Environment.Get("MSYSTEM")) && system.IsProcessOutput(givenOutput);

    private static bool IsWindows(MillerSystem system) => system.Platform.StartsWith("windows/", StringComparison.Ordinal);

    private int Run(SnipInvocation given, CancellableCalls calls)
    {
        MillerSystem surroundings = this.systemForOneRun(calls);
        TextWriter programError = MillerByteStreams.Output(given.Error, calls);
        SnipInvocation invocation = given with
        {
            Input = calls.Watch(MillerByteStreams.Input(given.Input)),
            Output = MillerByteStreams.Output(given.Output, calls),

            // Messages quote names, arguments and data; at a terminal their control characters are text (ADR-0415).
            Error = surroundings.ErrorIsTerminal(given.Error) ? new MillerMessageWriter(programError) : programError,
        };
        MillerSystem system = surroundings with
        {
            IsTerminal = _ => surroundings.IsTerminal(given.Output),
            IsProcessOutput = _ => surroundings.IsProcessOutput(given.Output),
        };
        using MillerFloatOutputFormat floatFormat = MillerFloatOutputFormat.StartRun();
        using MillerErrorReasons errorReasons = MillerErrorReasons.StartRun();
        using MillerRunColours runColours = MillerRunColours.StartRun();
        MillerOutputColours outputColours = new(UserSettingsGate.WithoutIgnoredSettings(system.Environment.Get), system.IsProcessOutput(invocation.Output));
        try
        {
            if (ArgumentsAreExpanded(system, given.Output))
            {
                MillerWindowsArguments arguments = MillerWindowsArguments.Of(given.Arguments, system.CommandLine(), system.Files.NamesInFolder);
                invocation.Error.Write(arguments.ErrorText);
                if (arguments.Panics)
                {
                    return EndedByPanic;
                }

                invocation = invocation with { Arguments = arguments.Values };
            }

            return new MillerRun(system, invocation, this.portedVerbs, new MillerRunSettings(floatFormat, errorReasons, runColours, outputColours, programError)).Run();
        }
        catch (OutputReaderGoneException)
        {
            // MillerRun answers for records; this is for help, whose failed writes mlr ignores on Windows.
            return IsWindows(system) ? SnipExitCodes.Success : EndedByClosedPipe;
        }
        finally
        {
            system.Processes.EndCommands();
        }
    }
}
