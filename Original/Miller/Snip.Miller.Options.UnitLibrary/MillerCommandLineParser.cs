namespace Snip.Miller.Options;

/// <summary>
/// Parses Miller's command line, <c>mlr [main flags] verb [verb args] [then verb ...] [files]</c>,
/// in upstream's two passes. The first pass expands a leading <c>-s</c>, splits bundled
/// flags, checks every main flag, splits the verb chain on <c>then</c> (each verb measures its
/// own arguments through <see cref="MillerOptionSeams.ScanVerb"/>) and takes the rest as file
/// names. Main flags may also follow the chain after a <c>--</c> (each verb stops its own
/// arguments there), and a <c>then</c> after them carries the chain on. The second pass reads <c>.mlrrc</c> and then applies the main flags in order.
/// </summary>
public static class MillerCommandLineParser
{
    private static readonly HashSet<string> InformationFlags = new(StringComparer.Ordinal)
    {
        "--version", "--bare-version", "-h", "--help", "-g", "-l", "-L", "-f", "-F", "-k", "-K",
    };

    private static readonly HashSet<string> TerminalNames = new(StringComparer.Ordinal)
    {
        "terminal-list", "completion", "help", "mcp", "regtest", "repl", "script", "skill", "version", "which",
    };

    /// <summary>Parses <paramref name="arguments"/>, the command line after the program name.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="seams">The environment, the file reader and the verbs' argument scanner.</param>
    /// <returns>The parsed command line.</returns>
    public static MillerCommandLine Parse(IReadOnlyList<string> arguments, MillerOptionSeams seams)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(seams);
        (IReadOnlyList<string> expanded, string? error) = MillerArgumentFile.Expand(arguments, seams.ReadFile);
        if (error is not null)
        {
            return MillerCommandLine.ForError(error);
        }

        PassOne pass = new(MillerShortFlagSplitter.Split(expanded), seams);
        return pass.Run() ?? pass.RunPassTwo();
    }

    private sealed class PassOne(List<string> arguments, MillerOptionSeams seams)
    {
        private readonly MillerOptions scratch = new();
        private readonly List<List<string>> flagSequences = [];
        private readonly List<MillerVerbSegment> verbs = [];
        private readonly List<string> dataFileNames = [];
        private List<string>? terminal;
        private bool firstVerbIgnoresInput;
        private int index;

        public MillerCommandLine? Run()
        {
            bool done = false;
            while (!done && index < arguments.Count)
            {
                MillerCommandLine? stop = arguments[index].StartsWith('-') ? ScanFlag() : ScanWord(out done);
                if (stop is not null)
                {
                    return stop;
                }
            }

            return terminal is null ? TakeFileNames() : null;
        }

        public MillerCommandLine RunPassTwo()
        {
            MillerOptions options = new();
            ApplyEnvironment(options);
            MillerFlagResult? stop = LoadRc(options) ?? ApplyFlags(options);
            if (stop is not null)
            {
                return Stop(stop);
            }

            return terminal is not null ? MillerCommandLine.ForTerminal(options, terminal) : Finish(options);
        }

        private MillerCommandLine? ScanFlag()
        {
            string argument = arguments[index];
            if (InformationFlags.Contains(argument))
            {
                return MillerCommandLine.ForInformation(scratch, argument);
            }

            int start = index;
            MillerFlagResult? result = MillerFlagTable.TryParse(new MillerFlagInput(arguments, index, scratch, seams.ReadFile));
            if (result is null)
            {
                return SkipDoubleDash(argument);
            }

            if (!result.Continues)
            {
                return Stop(result);
            }

            index = result.NextIndex;
            flagSequences.Add(arguments.GetRange(start, Math.Min(index, arguments.Count) - start));
            return null;
        }

        private MillerCommandLine? SkipDoubleDash(string argument)
        {
            if (argument != "--")
            {
                return MillerCommandLine.ForError(MillerOptionMessages.NotRecognized(argument)) with { UnknownFlag = argument };
            }

            index++;
            return null;
        }

        private MillerCommandLine? ScanWord(out bool done)
        {
            string argument = arguments[index];
            bool first = verbs.Count == 0;
            terminal = first && TerminalNames.Contains(argument) ? arguments[index..] : null;
            done = terminal is not null || !(first || IsThen(argument));
            return done ? null : ScanVerb(argument);
        }

        private MillerCommandLine? ScanVerb(string argument)
        {
            index += IsThen(argument) ? 1 : 0;
            if (index >= arguments.Count)
            {
                return MillerCommandLine.ForError(MillerOptionMessages.ThenWithoutVerb);
            }

            string verb = arguments[index];
            return Accept(verb, seams.ScanVerb(verb, arguments, index));
        }

        private MillerCommandLine? Accept(string verb, MillerVerbScan scan)
        {
            if (scan.Outcome == MillerVerbScanOutcome.Consumed)
            {
                return Take(verb, scan);
            }

            if (scan.Outcome == MillerVerbScanOutcome.NotFound)
            {
                return MillerCommandLine.ForError(MillerOptionMessages.VerbNotFound(verb)) with { UnknownVerb = verb };
            }

            return scan.Outcome == MillerVerbScanOutcome.Exited
                ? MillerCommandLine.ForVerbExit(scan.ExitCode)
                : MillerCommandLine.ForError(scan.ErrorMessage!);
        }

        private MillerCommandLine? Take(string verb, MillerVerbScan scan)
        {
            if (verbs.Count == 0)
            {
                firstVerbIgnoresInput = scan.IgnoresInput;
            }

            verbs.Add(new MillerVerbSegment(verb, arguments[(index + 1)..scan.End]));
            index = scan.End;
            return null;
        }

        private MillerCommandLine? TakeFileNames()
        {
            dataFileNames.AddRange(arguments.Skip(index));
            if (verbs.Count > 0)
            {
                return null;
            }

            if (arguments.Count == 0)
            {
                return MillerCommandLine.ForUsage();
            }

            verbs.Add(new MillerVerbSegment("cat", []));
            return null;
        }

        private static bool IsThen(string argument) => argument is "then" or "+";

        private MillerCommandLine Stop(MillerFlagResult result)
            => result.ErrorMessage is not null
                ? MillerCommandLine.ForError(result.ErrorMessage)
                : MillerCommandLine.ForInformation(scratch, result.InformationRequest!);

        private void ApplyEnvironment(MillerOptions options)
        {
            string? floatFormat = seams.ReadEnvironmentVariable("MLR_OFMT");
            if (!string.IsNullOrEmpty(floatFormat))
            {
                options.Writer.FloatOutputFormat = floatFormat;
            }

            options.Writer.FailOnDataError = !string.IsNullOrEmpty(seams.ReadEnvironmentVariable("MLR_FAIL_ON_DATA_ERROR"));
        }

        private MillerFlagResult? LoadRc(MillerOptions options)
        {
            string profile = ProfileName();
            if (!flagSequences.Exists(sequence => sequence[0] == "--norc"))
            {
                return new MillerRcLoader(options, profile, seams).Load();
            }

            return profile == ""
                ? null
                : MillerFlagResult.Error($"mlr: --profile \"{profile}\" was specified along with --norc, which disables .mlrrc processing.");
        }

        private string ProfileName()
        {
            List<string>? profile = flagSequences.LastOrDefault(sequence => sequence[0] is "--profile" or "-P");
            return profile is null ? "" : profile[1];
        }

        // Pass one already stopped at any flag that fails or asks for information, so only
        // a file --files reads between the passes can fail here.
        private MillerFlagResult? ApplyFlags(MillerOptions options)
            => flagSequences
                .Select(sequence => MillerFlagTable.TryParse(new MillerFlagInput(sequence, 0, options, seams.ReadFile))!)
                .FirstOrDefault(result => !result.Continues);

        private MillerCommandLine Finish(MillerOptions options)
        {
            options.NoInput |= firstVerbIgnoresInput;
            options.FileNames.AddRange(dataFileNames);
            if (options.NoInput)
            {
                options.FileNames.Clear();
            }

            return options.DoInPlace && options.FileNames.Count == 0
                ? MillerCommandLine.ForError(MillerOptionMessages.InPlaceWithoutFiles)
                : MillerCommandLine.ForRun(options, verbs);
        }
    }
}
