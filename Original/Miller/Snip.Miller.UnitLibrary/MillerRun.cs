using Snip.Command.Abstractions;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.VerbWiring;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// One <c>snip data</c> run, as mlr 6.24.0's <c>main</c>: the command line in Miller's two passes (each verb measures
/// its arguments; help and flag errors stop there), then the information flags and terminals, or the input reader
/// checked, the verbs built in chain order, the writer made, and the record stream run.
/// </summary>
/// <param name="system">The surroundings.</param>
/// <param name="invocation">The arguments and the standard streams.</param>
internal sealed class MillerRun(MillerSystem system, SnipInvocation invocation)
{
    /// <summary>What a shell reports for a program that SIGPIPE ended: 128 and the signal's number.</summary>
    private const int EndedByClosedPipe = 141;

    private readonly MillerOutput output = new(invocation.Output, invocation.Error);

    /// <summary>Runs.</summary>
    /// <returns>The exit code.</returns>
    public int Run()
    {
        MillerOptionSeams seams = new(system.Environment.Get, system.Files.ReadText, this.ScanVerb);
        MillerCommandLine commandLine = MillerCommandLineParser.Parse(invocation.Arguments, seams);
        return commandLine.Outcome switch
        {
            MillerCommandLineOutcome.Run => this.RunChainWhileOutputIsRead(commandLine.Options, commandLine.Verbs),
            MillerCommandLineOutcome.Terminal => MillerHelp.Terminal(commandLine.TerminalArguments, system.Platform, invocation.Output, invocation.Error),
            MillerCommandLineOutcome.Information => MillerHelp.Information(commandLine.Request, invocation.Output, invocation.Error),
            MillerCommandLineOutcome.VerbExited => commandLine.ExitCode,
            _ => this.Fail(commandLine.ErrorMessage + "\n", commandLine.ExitCode),
        };
    }

    private MillerVerbScan ScanVerb(string verb, IReadOnlyList<string> arguments, int verbIndex)
    {
        if (!MillerVerbCatalogue.Ported.TryGetValue(verb, out IMillerVerb? millerVerb))
        {
            return MillerVerbCatalogue.MillerVerbNames.Contains(verb)
                ? MillerVerbScan.Exited(MillerHelp.NotYetPorted($"verb {verb}", invocation.Error))
                : MillerVerbScan.NotFound();
        }

        MillerVerbAnswer answer = millerVerb.Scan(arguments, verbIndex, system.Files.ReadText);
        return answer.Continues ? MillerVerbScan.Consumed(answer.End) : MillerVerbScan.Exited(this.Print(answer));
    }

    /// <summary>Runs the chain, ending as mlr does when the program reading its output has gone: an error on Windows, killed by the signal elsewhere.</summary>
    private int RunChainWhileOutputIsRead(MillerOptions options, IReadOnlyList<MillerVerbSegment> segments)
    {
        try
        {
            return this.RunChain(options, segments);
        }
        catch (OutputReaderGoneException)
        {
            return system.Platform.StartsWith("windows/", StringComparison.Ordinal)
                ? this.Fail("mlr: write /dev/stdout: The pipe is being closed.\n", 1)
                : EndedByClosedPipe;
        }
    }

    private int RunChain(MillerOptions options, IReadOnlyList<MillerVerbSegment> segments)
    {
        string? unported = MillerUnportedOptions.Find(options);
        if (unported is not null)
        {
            return MillerHelp.NotYetPorted(unported, invocation.Error);
        }

        JsonListInput jsonList = new();
        int? formatFailure = this.CheckFormat(() => MillerRecordReaders.Create(options, jsonList, MillerFormatSettings.Columns(options.Reader), "(stdin)"));
        if (formatFailure is int readerExit)
        {
            return readerExit;
        }

        MillerFunctionRegistry functions = MillerFunctionRegistrars.CreateRegistry();
        MillerFunctionContext context = MillerDslSeams.FunctionContext(system, options, this.output);
        MillerVerbSeams seams = new(
            options,
            system.Files.ReadText,
            MillerDslSeams.Environment(system, options, functions, context, this.output),
            new MillerJoinLeftRecords(options, system.Files, system.Files.ReadText, invocation.Output));
        List<IRecordTransformer> transformers = [];
        foreach (MillerVerbSegment segment in segments)
        {
            MillerVerbAnswer answer = MillerVerbCatalogue.Ported[segment.Name].Build([segment.Name, .. segment.Arguments], seams);
            if (!answer.Continues)
            {
                return this.Print(answer);
            }

            this.Print(answer);
            transformers.Add(answer.Transformer!);
        }

        return this.Stream(options, transformers, jsonList, new MillerCollectionText(functions, context));
    }

    private int Stream(MillerOptions options, List<IRecordTransformer> transformers, JsonListInput jsonList, MillerCollectionText collectionText)
    {
        IRecordWriter? writer = null;
        int? formatFailure = this.CheckFormat(() => writer = RecordWriterCatalogue.Create(options.Writer.OutputFileFormat, MillerFormatSettings.Output(options.Writer, jsonList)));
        if (formatFailure is int writerExit)
        {
            return writerExit;
        }

        MillerChain chain = new(transformers, new MillerWriterSink(writer!, options, this.output, collectionText));
        try
        {
            return new MillerRecordStream(options, system.Files, invocation.Input, this.output, jsonList).Run(chain, writer!);
        }
        catch (FormatNotYetPortedException exception)
        {
            this.output.DropHeld();
            return MillerHelp.NotYetPorted($"the {exception.Message} format", invocation.Error);
        }
    }

    private int? CheckFormat(Func<object> make)
    {
        try
        {
            make();
            return null;
        }
        catch (MillerFormatException exception)
        {
            return this.Fail(exception.Message + "\n", 1);
        }
        catch (FormatNotYetPortedException exception)
        {
            return MillerHelp.NotYetPorted($"the {exception.Message} format", invocation.Error);
        }
    }

    private int Print(MillerVerbAnswer answer)
    {
        invocation.Output.Write(answer.StandardOutput);
        invocation.Error.Write(answer.StandardError);
        return answer.ExitCode;
    }

    private int Fail(string standardError, int exitCode)
    {
        invocation.Error.Write(standardError);
        return exitCode;
    }
}
