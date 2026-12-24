using Snip.Command.Abstractions;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Gen;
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
/// <param name="portedVerbs">The verbs snip has ported, by name; any other of mlr's verbs answers not yet ported, exit 2.</param>
internal sealed class MillerRun(MillerSystem system, SnipInvocation invocation, IReadOnlyDictionary<string, IMillerVerb> portedVerbs)
{
    /// <summary>What a shell reports for a program that SIGPIPE ended: 128 and the signal's number.</summary>
    private const int EndedByClosedPipe = 141;

    private readonly MillerOutput output = new(invocation.Output, invocation.Error);

    /// <summary>Whether this run may start no program. One way, as in mlr: nothing sets it back to <see langword="false"/>.</summary>
    private bool commandsAreDisabled = CommandRefusingProcesses.IsAskedForBy(system.Environment.Get("MLR_NO_SHELL"));

    /// <summary>What each verb of the chain says of type inference (<see cref="MillerVerbAnswer.TypeInference"/>), in chain order.</summary>
    private readonly List<MillerTypeInference> verbTypeInferences = [];

    /// <summary>Runs.</summary>
    /// <returns>The exit code.</returns>
    public int Run()
    {
        MillerOptionSeams seams = new(system.Environment.Get, system.Files.ReadText, this.ScanVerb);
        MillerCommandLine commandLine = MillerCommandLineParser.Parse(invocation.Arguments, seams);
        if (this.commandsAreDisabled || commandLine.Options.NoShell)
        {
            // Everything below reaches programs only through these processes, so none can start.
            system = system with { Processes = new CommandRefusingProcesses(system.Processes) };
        }

        return this.Answer(commandLine);
    }

    /// <summary>Does what the command line asks for and gives the exit code.</summary>
    private int Answer(MillerCommandLine commandLine) =>
        commandLine.Outcome switch
        {
            MillerCommandLineOutcome.Run or MillerCommandLineOutcome.Terminal => this.FailOnUnknownTimeZone(commandLine.Options) ?? this.RunChainOrTerminal(commandLine),
            MillerCommandLineOutcome.Information => MillerHelp.Information(commandLine.Request, portedVerbs, invocation.Output, invocation.Error),
            MillerCommandLineOutcome.VerbExited => commandLine.ExitCode,
            _ => this.Fail(commandLine.ErrorMessage + "\n", commandLine.ExitCode),
        };

    private int RunChainOrTerminal(MillerCommandLine commandLine) =>
        commandLine.Outcome == MillerCommandLineOutcome.Run
            ? this.RunChainWhileOutputIsRead(commandLine.Options, commandLine.Verbs)
            : MillerHelp.Terminal(commandLine.TerminalArguments, portedVerbs, system.Platform, invocation.Output, invocation.Error);

    /// <summary>Puts <c>--tz</c> in the environment, as mlr does, and gives the exit code when <c>TZ</c> then names no time zone.</summary>
    private int? FailOnUnknownTimeZone(MillerOptions options)
    {
        if (options.TimeZone is not null)
        {
            system.Environment.Set("TZ", options.TimeZone);
        }

        string? error = new MillerTimeZoneVariable(system.Environment, system.TimeZones).Error();
        return error is null ? null : this.Fail(error, 1);
    }

    private MillerVerbScan ScanVerb(string verb, IReadOnlyList<string> arguments, int verbIndex)
    {
        if (!portedVerbs.TryGetValue(verb, out IMillerVerb? millerVerb))
        {
            return MillerVerbCatalogue.MillerVerbNames.Contains(verb)
                ? MillerVerbScan.Exited(MillerHelp.NotYetPorted($"verb {verb}", invocation.Error))
                : MillerVerbScan.NotFound();
        }

        MillerVerbAnswer answer = millerVerb.Scan(arguments, verbIndex, system.Files.ReadText);
        this.commandsAreDisabled |= answer.DisablesCommands;
        this.verbTypeInferences.Add(answer.TypeInference);
        return answer.Continues ? MillerVerbScan.Consumed(answer.End, millerVerb.IgnoresInput) : MillerVerbScan.Exited(this.Print(answer));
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

        string? refusal = InputRefusal(options);
        if (refusal is not null)
        {
            return this.Fail(refusal, 2);
        }

        using MillerPrepipe prepipe = new(system.Processes, invocation.Input);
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
            new MillerJoinLeftRecords(options, new MillerInputOpener(system.Files, invocation.Error, prepipe), system.Files.ReadText),
            system.Files,
            invocation.Error)
        {
            WarnedUnflattenNames = this.output.WarnedUnflattenNames,
        };
        List<IRecordTransformer> transformers = [];
        StartTypeInference(options, this.verbTypeInferences);
        return this.BuildVerbs(segments, seams, transformers) ?? this.Stream(options, transformers, jsonList, prepipe, new MillerCollectionText(functions, context));
    }

    /// <summary>Says why snip does not open one of the input files the run would read, before any of them is read.</summary>
    private static string? InputRefusal(MillerOptions options) =>
        options.NoInput || options.Reader.InputFileFormat == GenRecordReader.FormatName
            ? null
            : options.FileNames.Select(fileName => MillerInputOpener.Refusal(fileName, options.Reader)).FirstOrDefault(refusal => refusal is not null);

    /// <summary>
    /// Sets the type inference the verbs are built with until one names another: mlr reads every flag twice and has one inference for the whole
    /// program, so without a main flag the first verb already sees what the last verb asked for on the first reading (measured).
    /// </summary>
    private static void StartTypeInference(MillerOptions options, IEnumerable<MillerTypeInference> verbTypeInferences)
    {
        if (options.TypeInference == MillerTypeInference.Default)
        {
            options.TypeInference = verbTypeInferences.LastOrDefault(typeInference => typeInference != MillerTypeInference.Default);
        }
    }

    /// <summary>Changes the run's type inference to the one a verb's flags ask for, if they do, as mlr does just before it builds the verb.</summary>
    private static void ApplyTypeInference(MillerOptions options, MillerTypeInference typeInference)
    {
        if (typeInference != MillerTypeInference.Default)
        {
            options.TypeInference = typeInference;
        }
    }

    /// <summary>Builds the verbs in chain order; gives the exit code when one of them ends the run.</summary>
    private int? BuildVerbs(IReadOnlyList<MillerVerbSegment> segments, MillerVerbSeams seams, List<IRecordTransformer> transformers)
    {
        foreach ((MillerVerbSegment segment, MillerTypeInference typeInference) in segments.Zip(this.verbTypeInferences))
        {
            ApplyTypeInference(seams.Options, typeInference);
            IMillerVerb verb = portedVerbs[segment.Name];
            MillerVerbAnswer answer = verb.Build([segment.Name, .. segment.Arguments], seams);
            if (!answer.Continues)
            {
                return this.Print(answer);
            }

            this.Print(answer);
            transformers.Add(verb.IgnoresInput ? new BatchedSourceTransformer(answer.Transformer!, this.output) : answer.Transformer!);
        }

        return null;
    }

    private int Stream(MillerOptions options, List<IRecordTransformer> transformers, JsonListInput jsonList, MillerPrepipe prepipe, MillerCollectionText collectionText)
    {
        FieldTextStyle fieldText = MillerFormatSettings.FieldText(options, system.IsTerminal(invocation.Output));
        IRecordWriter? writer = null;
        int? formatFailure = this.CheckFormat(() => writer = RecordWriterCatalogue.Create(options.Writer.OutputFileFormat, MillerFormatSettings.Output(options.Writer, jsonList, fieldText)));
        if (formatFailure is int writerExit)
        {
            return writerExit;
        }

        MillerChain chain = new(transformers, new MillerWriterSink(writer!, options, this.output, collectionText));
        MillerInputOpener opener = new(system.Files, invocation.Error, prepipe) { IgnoresFurtherRecords = () => chain.IgnoresFurtherRecords };
        try
        {
            return new MillerRecordStream(options, opener, invocation.Input, this.output, jsonList).Run(chain, writer!);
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
