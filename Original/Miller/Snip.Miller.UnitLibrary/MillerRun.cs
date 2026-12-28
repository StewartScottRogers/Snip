using System.Globalization;
using Snip.Command.Abstractions;
using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Dsl.Functions.ConversionFunctions;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Gen;
using Snip.Miller.Formats.Json;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.VerbWiring;
using Snip.StandardStreams;
using Snip.UserSettings;

namespace Snip.Miller;

/// <summary>
/// One <c>snip data</c> run, as mlr 6.24.0's <c>main</c>: the command line in Miller's two passes (each verb measures
/// its arguments; help and flag errors stop there), then the information flags and terminals, or the input reader
/// checked, the verbs built in chain order, the writer made, and the record stream run.
/// </summary>
/// <param name="system">The surroundings.</param>
/// <param name="invocation">The arguments and the standard streams.</param>
/// <param name="portedVerbs">The verbs snip has ported, by name; any other of mlr's verbs answers not yet ported, exit 2.</param>
/// <param name="settings">What the command's runs share.</param>
/// <param name="rewritten">The one file of <c>-I</c> this run rewrites, or <see langword="null"/> for the run of the whole command line.</param>
internal sealed class MillerRun(MillerSystem system, SnipInvocation invocation, IReadOnlyDictionary<string, IMillerVerb> portedVerbs, MillerRunSettings settings, MillerRewrittenFile? rewritten = null)
{
    /// <summary>What a shell reports for a program that SIGPIPE ended: 128 and the signal's number.</summary>
    private const int EndedByClosedPipe = 141;

    private readonly MillerOutput output = new(invocation.Output, invocation.Error, rewritten?.Output, invocation.Cancellation)
    {
        ProgramError = settings.ProgramError,
        DirectMessages = system.IsTerminal(invocation.Output) ? new MillerMessageWriter(invocation.Output) : invocation.Output,
    };

    /// <summary>When this run started, on the clock that <c>--time</c> reads.</summary>
    private readonly long startedAt = system.Clock.GetTimestamp();

    /// <summary>Whether this run may start no program. One way, as in mlr: nothing sets it back to <see langword="false"/>.</summary>
    private bool commandsAreDisabled = CommandRefusingProcesses.IsAskedForBy(UserSettingsGate.WithoutIgnoredSettings(system.Environment.Get)("MLR_NO_SHELL"));

    /// <summary>Whether an error of the command line is written as JSON (<c>--errors-json</c>); never for the runs of <c>-I</c>'s files, as in mlr.</summary>
    private readonly bool errorsAreJson = rewritten is null && MillerStructuredError.IsAskedFor(invocation.Arguments, UserSettingsGate.WithoutIgnoredSettings(system.Environment.Get));

    /// <summary>What each verb of the chain says of type inference (<see cref="MillerVerbAnswer.TypeInference"/>), in chain order.</summary>
    private readonly List<MillerTypeInference> verbTypeInferences = [];

    /// <summary>What the colour flags of each verb of the chain ask for, in chain order.</summary>
    private readonly List<MillerVerbColours> verbColours = [];

    /// <summary>Gets a value indicating whether the record stream ran and succeeded: false also when a run ends well without it, as for <c>put -X</c>.</summary>
    public bool HasStreamedEverything { get; private set; }

    /// <summary>Runs.</summary>
    /// <returns>The exit code.</returns>
    public int Run()
    {
        MillerOptionSeams seams = new(UserSettingsGate.WithoutIgnoredSettings(system.Environment.Get), system.Files.ReadText, this.ScanVerb);
        MillerCommandLine commandLine = MillerCommandLineParser.Parse(invocation.Arguments, seams);
        if (this.commandsAreDisabled || commandLine.Options.NoShell)
        {
            // Everything below reaches programs only through these processes, so none can start.
            system = system with { Processes = new CommandRefusingProcesses(system.Processes) };
        }

        settings.ErrorReasons.AreKept = commandLine.Options.Writer.FailOnDataError;
        this.verbColours.ForEach(colours => colours.ApplyTo(commandLine.Options));
        settings.RunColours.Colours = settings.OutputColours.OfText(commandLine.Options, isTerminal: false);
        return this.Answer(commandLine);
    }

    /// <summary>Does what the command line asks for and gives the exit code.</summary>
    private int Answer(MillerCommandLine commandLine) =>
        commandLine.Outcome switch
        {
            MillerCommandLineOutcome.Run or MillerCommandLineOutcome.Terminal => this.FailOnUnknownTimeZone(commandLine.Options) ?? this.FailOnUnusableFloatFormat(commandLine.Options.Writer.FloatOutputFormat) ?? this.RunChainOrTerminal(commandLine),
            MillerCommandLineOutcome.Information => MillerHelp.Information(commandLine.Request, portedVerbs, this.HelpHeading(commandLine.Options), invocation.Output, invocation.Error),
            MillerCommandLineOutcome.VerbExited => commandLine.ExitCode,
            _ => this.FailOnCommandLine(commandLine),
        };

    private int FailOnCommandLine(MillerCommandLine commandLine) =>
        this.Fail(this.errorsAreJson ? MillerStructuredError.OfCommandLine(commandLine) : commandLine.ErrorMessage + "\n", commandLine.ExitCode);

    private int PrintStoppedBuild(MillerVerbAnswer answer) => this.Print(this.Reported(answer, MillerStructuredError.OfRunError));

    private int RunChainOrTerminal(MillerCommandLine commandLine) =>
        commandLine.Outcome == MillerCommandLineOutcome.Run
            ? this.RunChainWhileOutputIsRead(commandLine.Options, commandLine.Verbs)
            : MillerHelp.Terminal(commandLine.TerminalArguments, portedVerbs, this.HelpHeading(commandLine.Options), system.Platform, invocation.Output, invocation.Error);

    /// <summary>Gives what colours the names that head the parts of a help text.</summary>
    private Func<string, string> HelpHeading(MillerOptions options) => settings.OutputColours.OfHelpHeadings(options, system.IsTerminal(invocation.Output));

    /// <summary>Puts <c>--tz</c> in the environment, as mlr does, and gives the exit code when <c>TZ</c> then names no time zone.</summary>
    private int? FailOnUnknownTimeZone(MillerOptions options)
    {
        if (options.TimeZone is not null)
        {
            system.Environment.Set("TZ", options.TimeZone);
        }

        string? error = new MillerTimeZoneVariable(system.Environment, system.TimeZones).Error();
        return error is null ? null : this.FailBeforeRecords(error);
    }

    /// <summary>Puts <c>--ofmt</c> or <c>MLR_OFMT</c> in force, as mlr does before it builds a verb, and gives the exit code when it cannot be used.</summary>
    private int? FailOnUnusableFloatFormat(string userFormat)
    {
        if (userFormat.Length == 0)
        {
            return null;
        }

        settings.FloatFormat.FormatFloat = MillerFloatOutputFormatter.TryCreate(userFormat, out string? error);
        if (error is null)
        {
            return null;
        }

        // mlr writes this line twice: where it finds the fault, and as the error that ends the run.
        invocation.Output.Write(error + "\n");
        return this.FailBeforeRecords(error + "\n");
    }

    private int FailBeforeRecords(string standardError) => this.Fail(this.errorsAreJson ? MillerStructuredError.OfRunError(standardError) : standardError, 1);

    /// <summary>Gives a verb's answer with the error of one that ends the run as JSON, when that is asked for. Exit 2 is mlr's panic, which stays text.</summary>
    private MillerVerbAnswer Reported(MillerVerbAnswer answer, Func<string, string> asJson) =>
        this.errorsAreJson && !answer.Continues && answer.ExitCode == 1 && answer.StandardError.Length > 0
            ? answer with { StandardError = asJson(answer.StandardError) }
            : answer;

    private MillerVerbScan ScanVerb(string verb, IReadOnlyList<string> arguments, int verbIndex)
    {
        if (!portedVerbs.TryGetValue(verb, out IMillerVerb? millerVerb))
        {
            return MillerVerbCatalogue.MillerVerbNames.Contains(verb)
                ? MillerVerbScan.Exited(MillerHelp.NotYetPorted($"verb {verb}", invocation.Error))
                : MillerVerbScan.NotFound();
        }

        MillerVerbAnswer answer = millerVerb.Scan(arguments, verbIndex, system.Files);
        this.commandsAreDisabled |= answer.DisablesCommands;
        this.verbTypeInferences.Add(answer.TypeInference);
        this.verbColours.Add(answer.Colours);
        return answer.Continues
            ? MillerVerbScan.Consumed(answer.End, millerVerb.IgnoresInput)
            : MillerVerbScan.Exited(this.Print(this.Reported(answer, text => MillerStructuredError.OfVerbArguments(verb, text))));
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
        if (rewritten is not null)
        {
            options.FileNames.Clear();
            options.FileNames.Add(rewritten.Name);
        }

        return this.Refuse(options) ?? this.BuildAndStream(options, segments);
    }

    private int BuildAndStream(MillerOptions options, IReadOnlyList<MillerVerbSegment> segments)
    {
        using MillerPrepipe prepipe = new(system.Processes, invocation.Input);
        JsonListInput jsonList = new();
        int? formatFailure = this.CheckFormat(() => MillerRecordReaders.Create(options, jsonList, MillerFormatSettings.Columns(options.Reader), "(stdin)"));
        if (formatFailure is int readerExit)
        {
            return readerExit;
        }

        MillerFunctionRegistry functions = MillerFunctionRegistrars.CreateRegistry();
        MillerFunctionContext context = MillerDslSeams.FunctionContext(system, options, this.output);
        MillerVerbSeams seams = this.VerbSeams(options, MillerDslSeams.Environment(system, options, functions, context, this.output), prepipe);
        List<IRecordTransformer> transformers = [];
        StartTypeInference(options, this.verbTypeInferences);
        if (this.BuildVerbs(segments, seams, transformers) is int verbExit)
        {
            return verbExit;
        }

        int exitCode = this.OnlyChecks(options)
            ? this.RewriteFiles(options)
            : this.Stream(options, transformers, jsonList, prepipe, new MillerCollectionText(functions, context), segments[^1].Name == "flatten");
        this.ReportElapsedTime(options, exitCode);
        return exitCode;
    }

    /// <summary>
    /// Writes <c>--time</c>'s line after a chain that ran and succeeded: the seconds and the command line, an argument with a space or a tab in
    /// single quotes (measured). The runs of <c>-I</c>'s files write none; the run of the whole command line writes one.
    /// </summary>
    private void ReportElapsedTime(MillerOptions options, int exitCode)
    {
        if (exitCode != 0 || !options.PrintElapsedTime || rewritten is not null)
        {
            return;
        }

        double seconds = system.Clock.GetElapsedTime(this.startedAt).TotalSeconds;
        string arguments = string.Join(' ', invocation.Arguments.Select(argument => argument.AsSpan().IndexOfAny(' ', '\t') < 0 ? argument : "'" + argument + "'"));
        invocation.Error.Write(string.Create(CultureInfo.InvariantCulture, $"{seconds:F6} snip data {arguments}\n"));
    }

    /// <summary>Writes <c>--nr-progress-mod</c>'s line for a record from the input whose number is a multiple of <paramref name="every"/>; none when it is zero.</summary>
    private void ReportProgress(long every, RecordContext record)
    {
        if (every > 0 && record.RecordNumber % every == 0)
        {
            invocation.Error.Write(string.Create(CultureInfo.InvariantCulture, $"NR={record.RecordNumber} FNR={record.FileRecordNumber} FILENAME={record.FileName}\n"));
        }
    }

    /// <summary>Tells whether this run builds the verbs only to check them, before each file of <c>-I</c> gets a run of its own.</summary>
    private bool OnlyChecks(MillerOptions options) => options.DoInPlace && rewritten is null;

    private MillerVerbSeams VerbSeams(MillerOptions options, DslVerbEnvironment dsl, MillerPrepipe prepipe)
    {
        MillerInputOpener leftOpener = new(system.Files, invocation.Error, prepipe) { StopsAtLostInput = rewritten is not null };
        return new(options, system.Files.ReadText, dsl, () => new MillerJoinLeftRecords(options, leftOpener, system.Files.ReadText), system.Files, invocation.Error)
        {
            WarnedUnflattenNames = this.output.WarnedUnflattenNames,
        };
    }

    /// <summary>Says that a flag is not yet ported or that an input is not opened, and gives the exit code; <see langword="null"/> when neither is so.</summary>
    private int? Refuse(MillerOptions options)
    {
        if (MillerUnportedOptions.Find(options) is string unported)
        {
            return MillerHelp.NotYetPorted(unported, invocation.Error);
        }

        return InputRefusal(options) is string refusal ? this.Fail(refusal, 2) : null;
    }

    /// <summary>Rewrites the files of <c>-I</c>, each in a run of its own from the command line on, as mlr does.</summary>
    private int RewriteFiles(MillerOptions options) =>
        new MillerInPlaceRun(system.Files, options.Reader, invocation.Error, file => new MillerRun(system, invocation, portedVerbs, settings, file), invocation.Cancellation).Run(options.FileNames);

    /// <summary>Says why snip does not open one of the input files the run would read, before any of them is read.</summary>
    private static string? InputRefusal(MillerOptions options) =>
        options.DoInPlace || options.NoInput || options.Reader.InputFileFormat == GenRecordReader.FormatName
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

    /// <summary>
    /// Builds the verbs in chain order; gives the exit code when one of them ends the run. mlr builds them once before the first file of
    /// <c>-I</c> too, so <c>put -v</c> prints its tree once more than there are files (measured). That
    /// run (<see cref="OnlyChecks"/>) leaves out <c>tee</c> and <c>split</c>, which open what they write as they are built and would never close it.
    /// </summary>
    private int? BuildVerbs(IReadOnlyList<MillerVerbSegment> segments, MillerVerbSeams seams, List<IRecordTransformer> transformers)
    {
        foreach ((MillerVerbSegment segment, MillerTypeInference typeInference) in segments.Zip(this.verbTypeInferences))
        {
            ApplyTypeInference(seams.Options, typeInference);
            IMillerVerb verb = portedVerbs[segment.Name];
            if (this.OnlyChecks(seams.Options) && verb is OutputVerbAdapter)
            {
                continue;
            }

            seams.Options.Reader.SkipTrivialRecords |= verb.SkipsTrivialInputLines;
            MillerVerbAnswer answer = verb.Build([segment.Name, .. segment.Arguments], seams);
            if (!answer.Continues)
            {
                return this.PrintStoppedBuild(answer);
            }

            this.Print(answer);
            transformers.Add(verb.IgnoresInput ? new BatchedSourceTransformer(answer.Transformer!, this.output) : answer.Transformer!);
        }

        return null;
    }

    private int Stream(MillerOptions options, List<IRecordTransformer> transformers, JsonListInput jsonList, MillerPrepipe prepipe, MillerCollectionText collectionText, bool lastVerbIsFlatten)
    {
        bool isTerminal = rewritten is null && system.IsTerminal(invocation.Output);
        FieldTextStyle fieldText = MillerFormatSettings.FieldText(options, isTerminal, settings.OutputColours.OfText(options, isTerminal));
        IRecordWriter? writer = null;
        int? formatFailure = this.CheckFormat(() => writer = RecordWriterCatalogue.Create(options.Writer.OutputFileFormat, MillerFormatSettings.Output(options.Writer, jsonList, fieldText)));
        if (formatFailure is int writerExit)
        {
            return writerExit;
        }

        MillerChain chain = new(transformers, new MillerWriterSink(writer!, options, this.output, collectionText, lastVerbIsFlatten), invocation.Cancellation)
        {
            BeforeFirstVerb = record => this.ReportProgress(options.NrProgressMod, record),
        };
        MillerInputOpener opener = new(system.Files, invocation.Error, prepipe) { IgnoresFurtherRecords = () => chain.IgnoresFurtherRecords, Clock = system.Clock, StopsAtLostInput = rewritten is not null };
        try
        {
            int exitCode = new MillerRecordStream(options, opener, invocation.Input, this.output, jsonList) { FieldText = fieldText }.Run(chain, writer!);
            this.HasStreamedEverything = exitCode == 0;
            return exitCode;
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
            // mlr checks the input format while it reads the command line, and everything else here once the records stream.
            return exception.Message.StartsWith("mlr: unrecognized input format ", StringComparison.Ordinal)
                ? this.FailBeforeRecords(exception.Message + "\n")
                : this.Fail(exception.Message + "\n", 1);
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
