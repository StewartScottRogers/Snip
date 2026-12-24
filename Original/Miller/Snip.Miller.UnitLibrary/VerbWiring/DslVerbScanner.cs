using Snip.Miller.Dsl.Evaluator.Verbs;
using Snip.Miller.Options;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// Walks <c>put</c>'s or <c>filter</c>'s arguments as mlr 6.24.0's <c>transformerPutOrFilterParseCLI</c> does on the
/// first pass, with <c>doConstruct</c> false: flags until the first argument without a <c>-</c> (or <c>--</c>), any main
/// flag among them, then the expression unless <c>-f</c> or <c>-e</c> gave one. Nothing is read or parsed yet, so a
/// missing <c>-f</c> file or a bad expression is found only when the verb is built (measured: a later unknown verb
/// is reported first).
/// </summary>
/// <param name="verb">The verb.</param>
/// <param name="arguments">The command line.</param>
/// <param name="verbIndex">The index of the verb's name.</param>
/// <param name="readFile">Reads a file a main flag names.</param>
internal sealed class DslVerbScanner(DslVerb verb, IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile)
{
    private static readonly HashSet<string> Switches = new(StringComparer.Ordinal)
    {
        "-x", "-q", "-E", "-p", "-v", "-d", "-D", "-X", "--explain", "-w", "-W", "-z", "-S", "-F",
    };

    private static readonly HashSet<string> HelpFlags = new(StringComparer.Ordinal) { "-h", "--help" };

    private static readonly HashSet<string> ValueFlags = new(StringComparer.Ordinal) { "-f", "-e", "-s" };

    private readonly MillerOptions scratch = new();
    private int index = verbIndex + 1;
    private bool haveProgram;

    /// <summary>Walks the arguments.</summary>
    /// <returns>Where they end, or the help or error that stops the run.</returns>
    public MillerVerbAnswer Scan()
    {
        while (this.AtFlag())
        {
            MillerVerbAnswer? stop = this.TakeFlag(arguments[this.index++]);
            if (stop is not null)
            {
                return stop;
            }
        }

        return this.End();
    }

    private bool AtFlag() => this.index < arguments.Count && arguments[this.index].StartsWith('-') && arguments[this.index] != "--";

    private MillerVerbAnswer End()
    {
        if (this.haveProgram)
        {
            return this.Taken(this.index);
        }

        return this.index < arguments.Count
            ? this.Taken(this.index + 1)
            : this.Error("expression or -f/-e is required");
    }

    private MillerVerbAnswer Taken(int end) => MillerVerbAnswer.Ran(end, null) with { DisablesCommands = this.scratch.NoShell, TypeInference = this.scratch.TypeInference, Colours = MillerVerbColours.Of(this.scratch) };

    private MillerVerbAnswer? TakeFlag(string flag)
    {
        if (HelpFlags.Contains(flag))
        {
            return MillerVerbAnswer.Help(verb.Usage);
        }

        if (Switches.Contains(flag))
        {
            return null;
        }

        return ValueFlags.Contains(flag) ? this.TakeValue(flag) : this.TakeMainFlag();
    }

    private MillerVerbAnswer? TakeValue(string flag)
    {
        this.haveProgram |= flag != "-s";
        return this.index++ < arguments.Count ? null : this.Error($"option \"{flag}\" missing argument(s)");
    }

    private MillerVerbAnswer? TakeMainFlag()
    {
        MillerMainFlagParse parse = MillerMainFlags.Parse(arguments, this.index - 1, this.scratch, readFile);
        if (!parse.IsMainFlag)
        {
            return this.Error("option not recognized");
        }

        this.index = parse.End;
        return parse.ErrorMessage is null ? null : MillerVerbAnswer.Failed(parse.ErrorMessage);
    }

    private MillerVerbAnswer Error(string message) => MillerVerbAnswer.Failed($"mlr {verb.Name}: {message}");
}
