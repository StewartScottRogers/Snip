using System.Text;
using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Jq.Options;
using Snip.StandardStreams;

namespace Snip.Jq;

/// <summary>
/// <c>snip json</c>: query and transform JSON with the jq language. Ported from jq (https://github.com/jqlang/jq):
/// jq-1.8.2's options, output and exit codes, as jq runs with standard input and output not a terminal.
/// </summary>
public sealed class JqCommand : ISnipCommand
{
    private const int UsageError = 2;
    private const int OutputError = 2;

    /// <summary>What a shell reports for a program that SIGPIPE ended: 128 and the signal's number.</summary>
    private const int EndedByClosedPipe = 141;

    private readonly Func<CancellableCalls, JqSystem> systemForOneRun;

    /// <summary>Creates the command over the process's environment, the real disk and the system clock.</summary>
    public JqCommand()
        : this(JqSystem.ForOneRun)
    {
    }

    /// <summary>Creates the command over the given environment.</summary>
    /// <param name="system">The environment, files, platform and clock jq reads.</param>
    internal JqCommand(JqSystem system)
        : this(_ => system)
    {
    }

    /// <summary>Creates the command over an environment of its own for each run.</summary>
    /// <param name="systemForOneRun">Makes what one run reads, over the calls that its cancellation stops.</param>
    internal JqCommand(Func<CancellableCalls, JqSystem> systemForOneRun)
    {
        this.systemForOneRun = systemForOneRun;
    }

    /// <inheritdoc/>
    public string Name => "json";

    /// <inheritdoc/>
    public string Summary => "Query and transform JSON with the jq language";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("jq", new Uri("https://github.com/jqlang/jq"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => JqAiHelp.Text;

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled (ADR-0381, ADR-0439). What it wrote before stays written.</exception>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        using CancellableCalls calls = new(invocation.Cancellation);
        try
        {
            int exitCode = Run(invocation with { Input = calls.Watch(invocation.Input), Output = calls.Watch(invocation.Output), Error = calls.Watch(invocation.Error) }, systemForOneRun(calls));

            // What cancellation stopped may look to the run like an end or a failure of its own.
            invocation.Cancellation.ThrowIfCancellationRequested();
            return exitCode;
        }
        catch (Exception exception) when (invocation.Cancellation.IsCancellationRequested && exception is not OperationCanceledException)
        {
            throw new OperationCanceledException(new OperationCanceledException().Message, exception, invocation.Cancellation);
        }
    }

    private static int Run(SnipInvocation invocation, JqSystem system)
    {
        JqParseResult parsed = JqCommandLineParser.Parse(invocation.Arguments, system.Files);
        JqCommandLine commandLine = parsed.CommandLine;
        JqStreams streams = new(invocation.Output, invocation.Error, system.Windows && !commandLine.Binary);
        switch (parsed.Outcome)
        {
            case JqParseOutcome.Failed:
                streams.WriteError(Encoding.UTF8.GetString(parsed.StandardError));
                return parsed.ExitCode;
            case JqParseOutcome.ShowHelp:
                return WriteText(streams, JqUsageText.Help(system.Windows));
            case JqParseOutcome.ShowVersion:
                return WriteText(streams, JqUsageText.Version);
            case JqParseOutcome.ShowBuildConfiguration:
                return WriteText(streams, JqUsageText.BuildConfiguration(system.RuntimeIdentifier));
            case JqParseOutcome.RunTests:
                return RunProgram(system, commandLine, invocation, streams, parsed.TestArguments);
            default:
                return RunProgram(system, commandLine, invocation, streams, testArguments: null);
        }
    }

    private static int WriteText(JqStreams streams, string text)
    {
        streams.WriteOutput(text);
        return 0;
    }

    private static int NotYetPorted(JqStreams streams, string feature)
    {
        streams.WriteError($"snip json: {feature} is not yet ported from jq.\n");
        return UsageError;
    }

    private static int RunProgram(JqSystem system, JqCommandLine commandLine, SnipInvocation invocation, JqStreams streams, IReadOnlyList<string>? testArguments)
    {
        if (commandLine.DumpDisassembly || commandLine.DebugTrace || commandLine.DebugTraceAll)
        {
            return NotYetPorted(streams, "--debug-dump-disasm and --debug-trace");
        }

        try
        {
            return JqDeepStackRunner.Run(() => testArguments is null
                ? new JqRun(system, commandLine, invocation.Input, streams, invocation.Cancellation).Run()
                : new JqTestSuite(system, commandLine, invocation.Input, streams, invocation.Cancellation).Run(testArguments));
        }
        catch (OutputReaderGoneException)
        {
            return EndWithoutReader(system.Windows, streams);
        }
    }

    /// <summary>Ends as jq does when the program reading its output has gone: an error on Windows, killed by the signal elsewhere.</summary>
    private static int EndWithoutReader(bool windows, JqStreams streams)
    {
        if (!windows)
        {
            return EndedByClosedPipe;
        }

        streams.WriteError("jq: error: writing output failed: Invalid argument\n");
        return OutputError;
    }
}
