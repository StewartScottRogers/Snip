namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// Walks <c>put</c>'s or <c>filter</c>'s flags as mlr 6.24.0's <c>transformerPutOrFilterParseCLI</c>
/// does: flags end at the first argument that does not start with <c>-</c>, or at <c>--</c>; the DSL
/// expression follows unless <c>-f</c> or <c>-e</c> gave it.
/// </summary>
internal sealed class DslVerbCommandLine
{
    private static readonly Dictionary<string, Action<DslVerbSettings>> PlainFlags = new(StringComparer.Ordinal)
    {
        ["-x"] = settings => settings.InvertFilter = true,
        ["-q"] = settings => settings.SuppressRecords = true,
        ["-E"] = settings => settings.EchoDslString = true,
        ["-p"] = settings => settings.PrintTree = true,
        ["-v"] = settings => settings.EchoDslString = settings.PrintTree = true,
        ["-d"] = settings => settings.PrintParexMultiLine = true,
        ["-D"] = settings => settings.PrintParexOneLine = true,
        ["-X"] = settings => settings.ExitAfterParse = true,
        ["--explain"] = settings => settings.Explain = true,
        ["-S"] = _ => { },
        ["-F"] = _ => { },
    };

    private static readonly HashSet<string> UnportedFlags = new(StringComparer.Ordinal) { "-w", "-W", "-z" };

    private readonly IReadOnlyList<string> arguments;
    private readonly DslVerbEnvironment environment;
    private readonly string verb;
    private readonly string usage;
    private readonly DslVerbSettings settings = new();
    private readonly Dictionary<string, Action<string>> flagsWithValue;
    private int index;

    /// <summary>Initializes a new instance of the <see cref="DslVerbCommandLine"/> class.</summary>
    /// <param name="arguments">The command line after the program name.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    /// <param name="environment">The seams.</param>
    /// <param name="verb">The verb's name, <c>put</c> or <c>filter</c>.</param>
    /// <param name="usage">The verb's help text.</param>
    public DslVerbCommandLine(IReadOnlyList<string> arguments, int verbIndex, DslVerbEnvironment environment, string verb, string usage)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(environment);
        this.arguments = arguments;
        this.environment = environment;
        this.verb = verb;
        this.usage = usage;
        this.index = verbIndex + 1;
        this.flagsWithValue = new(StringComparer.Ordinal)
        {
            ["-f"] = this.LoadProgramFile,
            ["-e"] = expression =>
            {
                this.settings.DslStrings.Add(expression);
                this.settings.HaveDslStrings = true;
            },
            ["-s"] = this.settings.Presets.Add,
        };
    }

    /// <summary>Parses the flags and the expression, then builds the program.</summary>
    /// <returns>The answer.</returns>
    public DslVerbParse Parse()
    {
        try
        {
            if (this.ParseFlags())
            {
                return DslVerbParse.HelpRequested(this.usage);
            }

            this.TakeExpression();
        }
        catch (MillerDslException exception)
        {
            return DslVerbParse.Failed(string.Empty, exception.StandardErrorText);
        }

        return new DslVerbBuilder(this.environment, this.verb, this.settings).Build(this.index);
    }

    private bool ParseFlags()
    {
        while (this.IsAtFlag())
        {
            string flag = this.arguments[this.index++];
            if (flag is "-h" or "--help")
            {
                return true;
            }

            this.ApplyFlag(flag);
        }

        return false;
    }

    private bool IsAtFlag() =>
        this.index < this.arguments.Count && this.arguments[this.index].StartsWith('-') && this.arguments[this.index] != "--";

    private void ApplyFlag(string flag)
    {
        if (PlainFlags.TryGetValue(flag, out Action<DslVerbSettings>? apply))
        {
            apply(this.settings);
        }
        else if (this.flagsWithValue.TryGetValue(flag, out Action<string>? applyValue))
        {
            applyValue(this.TakeValue(flag));
        }
        else if (UnportedFlags.Contains(flag))
        {
            throw this.VerbError($"option \"{flag}\" is not yet ported to snip");
        }
        else
        {
            this.TakeWriterFlag();
        }
    }

    // Any other main flag sets the writer options of the verb's redirected output (Go's FLAG_TABLE.Parse over a
    // copy of the main options), so mlr --ojson put --ojsonl 'tee > "x", $*' writes JSON Lines to x.
    private void TakeWriterFlag()
    {
        int start = this.index - 1;
        int end = this.environment.Redirects.RecordWriters.ParseWriterFlag(this.arguments, start);
        if (end < 0)
        {
            throw this.VerbError("option not recognized");
        }

        this.settings.WriterFlags.AddRange(this.arguments.Skip(start).Take(end - start));
        this.index = end;
    }

    private string TakeValue(string flag) =>
        this.index < this.arguments.Count ? this.arguments[this.index++] : throw this.VerbError($"option \"{flag}\" missing argument(s)");

    private void TakeExpression()
    {
        if (this.settings.HaveDslStrings)
        {
            return;
        }

        if (this.index >= this.arguments.Count)
        {
            throw this.VerbError("expression or -f/-e is required");
        }

        this.settings.DslStrings.Add(this.arguments[this.index++]);
    }

    private void LoadProgramFile(string path)
    {
        try
        {
            this.settings.DslStrings.AddRange(this.environment.ProgramFiles.ReadPrograms(path));
        }
        catch (IOException exception)
        {
            throw this.VerbError($"cannot load DSL expression from file \"{path}\": {exception.Message}");
        }

        this.settings.HaveDslStrings = true;
    }

    private MillerDslException VerbError(string message) => new($"mlr {this.verb}: {message}\n");
}
