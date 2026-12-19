using System.Globalization;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// Walks a verb's own arguments as Miller's verb parsers do (<c>pkg/cli/verb_utils.go</c>):
/// flags start with <c>-</c>, the first argument that does not (or <c>--</c>) ends them, and a
/// flag's value is the next argument. A problem ends parsing with a <see cref="VerbParseStop"/>.
/// </summary>
internal sealed class VerbArguments
{
    private readonly IReadOnlyList<string> arguments;
    private readonly string usage;

    /// <summary>Initializes a new instance of the <see cref="VerbArguments"/> class at the first argument after the verb's name.</summary>
    public VerbArguments(IReadOnlyList<string> arguments, int verbIndex, string usage)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        this.arguments = arguments;
        this.usage = usage;
        this.Verb = arguments[verbIndex];
        this.Index = verbIndex + 1;
    }

    /// <summary>Gets the verb's name.</summary>
    public string Verb { get; }

    /// <summary>Gets the index of the next argument to read.</summary>
    public int Index { get; private set; }

    /// <summary>Runs a verb's parser, turning a <see cref="VerbParseStop"/> into the answer it carries.</summary>
    public static VerbParse Run(IReadOnlyList<string> arguments, int verbIndex, string usage, Func<VerbArguments, VerbParse> parse)
    {
        try
        {
            return parse(new VerbArguments(arguments, verbIndex, usage));
        }
        catch (VerbParseStop stop)
        {
            return stop.Answer;
        }
    }

    /// <summary>Takes the next flag, or says the flags have ended; <c>-h</c> and <c>--help</c> stop with the verb's help.</summary>
    public bool TryTakeFlag(out string flag)
    {
        flag = this.Peek() ?? string.Empty;
        if (!IsFlag(flag))
        {
            return false;
        }

        this.Index++;
        if (flag is "-h" or "--help")
        {
            throw new VerbParseStop(VerbParse.HelpRequested());
        }

        return true;
    }

    /// <summary>Gets the next argument without taking it, as Go's unchecked <c>args[argi]</c> does: past the end, Miller panics.</summary>
    public string PeekUnchecked()
    {
        this.ThrowIfPastEnd();
        return this.arguments[this.Index];
    }

    /// <summary>Gets the next argument without taking it, or <see langword="null"/> past the end.</summary>
    public string? Peek() => this.Index < this.arguments.Count ? this.arguments[this.Index] : null;

    /// <summary>Skips the next argument.</summary>
    public void Skip() => this.Index++;

    /// <summary>Stops unless there is a next argument to be <paramref name="flag"/>'s value (<c>VerbCheckArgCount</c>).</summary>
    public void RequireValue(string flag)
    {
        if (this.Index >= this.arguments.Count)
        {
            throw this.Error($"option \"{flag}\" missing argument(s)");
        }
    }

    /// <summary>Takes <paramref name="flag"/>'s value (<c>VerbGetStringArg</c>).</summary>
    public string TakeString(string flag)
    {
        this.RequireValue(flag);
        return this.arguments[this.Index++];
    }

    /// <summary>Takes <paramref name="flag"/>'s value split on commas, none for the empty string (<c>VerbGetStringArrayArg</c>).</summary>
    public IReadOnlyList<string> TakeList(string flag) => SplitList(this.TakeString(flag));

    /// <summary>Takes <paramref name="flag"/>'s value as a decimal int (<c>VerbGetIntArg</c>, which reads the value before checking it is there).</summary>
    public long TakeInt(string flag)
    {
        string text = this.PeekUnchecked();
        this.Index++;
        return TryParseInt(text, out long value) ? value : throw this.Error($"could not scan flag \"{text}\" argument \"{text}\" as int");
    }

    /// <summary>Makes the stop for an error message, prefixed <c>mlr {verb}: </c>.</summary>
    public VerbParseStop Error(string message) => new(VerbParse.Failed($"mlr {this.Verb}: {message}"));

    /// <summary>Makes the stop for a flag the verb does not know.</summary>
    public VerbParseStop NotRecognized(string flag) => this.Error($"option \"{flag}\" not recognized");

    /// <summary>Makes the stop for a flag the verb does not know, after its usage on standard error (as <c>head</c> and <c>tail</c> do).</summary>
    public VerbParseStop NotRecognizedAfterUsage(string flag) =>
        new(VerbParse.FailedAfterUsage(this.usage, $"mlr {this.Verb}: option \"{flag}\" not recognized"));

    /// <summary>Makes the answer of a verb that took its flags.</summary>
    public VerbParse Parsed(Records.IRecordTransformer transformer) => VerbParse.Parsed(this.Index, transformer);

    /// <summary>Splits on commas as Miller's <c>lib.SplitString</c> does: the empty string gives no names.</summary>
    public static IReadOnlyList<string> SplitList(string text) => text.Length == 0 ? [] : text.Split(',');

    /// <summary>Parses a decimal int with an optional sign, as Go's <c>strconv.ParseInt(text, 10, 64)</c>.</summary>
    public static bool TryParseInt(string text, out long value) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    private static bool IsFlag(string argument) => argument.StartsWith('-') && argument != "--";

    private void ThrowIfPastEnd()
    {
        if (this.Index >= this.arguments.Count)
        {
            throw new VerbParseStop(VerbParse.IndexOutOfRange(this.arguments.Count + 1));
        }
    }
}
