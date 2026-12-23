namespace Snip.Miller.Verbs.Contracts;

/// <summary>
/// Walks a verb's arguments on mlr's command line, as Go's <c>argi</c> does in each verb's parser, and takes flag
/// values as Miller's <c>pkg/cli/verb_utils.go</c> does. Each <c>Take</c> method gives <see langword="null"/>, or the
/// result that stops the run when the value is missing or wrong.
/// </summary>
/// <param name="verb">The verb's name, for messages.</param>
/// <param name="arguments">The whole argument list.</param>
/// <param name="verbIndex">The index of the verb's name.</param>
public sealed class VerbArgumentCursor(string verb, IReadOnlyList<string> arguments, int verbIndex)
{
    /// <summary>Gets the verb's name.</summary>
    public string Verb { get; } = verb;

    /// <summary>Gets the index of the next argument to read.</summary>
    public int Index { get; private set; } = verbIndex + 1;

    /// <summary>Gets a value indicating whether every argument has been read.</summary>
    public bool AtEnd => this.Index >= arguments.Count;

    /// <summary>Gets a value indicating whether the next argument is a flag: it starts with <c>-</c> and is not <c>--</c>.</summary>
    public bool AtFlag => !this.AtEnd && this.Current.StartsWith('-') && this.Current != "--";

    /// <summary>Gets the next argument to read.</summary>
    public string Current => arguments[this.Index];

    /// <summary>Moves past the current argument.</summary>
    public void Advance() => this.Index++;

    /// <summary>Makes the result of a wrong flag or argument, as Go's <c>VerbErrorf</c>: <c>mlr {verb}: {message}</c>, exit 1.</summary>
    /// <param name="message">The message after the verb's name, without a newline.</param>
    /// <returns>The result.</returns>
    public VerbParseResult Error(string message) => VerbParseResult.Failed($"mlr {this.Verb}: {message}");

    /// <summary>Takes the value after a flag, as Go's <c>VerbGetStringArg</c>.</summary>
    /// <param name="flag">The flag, for the message.</param>
    /// <param name="store">Receives the value.</param>
    /// <returns><see langword="null"/>, or the result that stops the run.</returns>
    public VerbParseResult? TakeText(string flag, Action<string> store)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (this.AtEnd)
        {
            return this.Error($"option \"{flag}\" missing argument(s)");
        }

        store(this.Current);
        this.Advance();
        return null;
    }

    /// <summary>Takes the value after a flag split on commas, as Go's <c>VerbGetStringArrayArg</c>: an empty value gives no names.</summary>
    /// <param name="flag">The flag, for the message.</param>
    /// <param name="store">Receives the names.</param>
    /// <returns><see langword="null"/>, or the result that stops the run.</returns>
    public VerbParseResult? TakeNames(string flag, Action<IReadOnlyList<string>> store)
    {
        ArgumentNullException.ThrowIfNull(store);
        return this.TakeText(flag, value => store(SplitNames(value)));
    }

    /// <summary>Takes the value after a flag as a decimal int, as Go's <c>VerbGetIntArg</c>, whose message names the value where the flag belongs.</summary>
    /// <param name="store">Receives the int.</param>
    /// <returns><see langword="null"/>, or the result that stops the run; a missing value is Go's panic, exit 2.</returns>
    public VerbParseResult? TakeInt(Action<long> store) => this.TakeNumber(store, GoNumberText.TryParseInt, "int");

    /// <summary>Takes the value after a flag as a float, as Go's <c>VerbGetFloatArg</c>, whose message names the value where the flag belongs.</summary>
    /// <param name="store">Receives the float.</param>
    /// <returns><see langword="null"/>, or the result that stops the run; a missing value is Go's panic, exit 2.</returns>
    public VerbParseResult? TakeFloat(Action<double> store) => this.TakeNumber(store, GoNumberText.TryParseFloat, "float");

    /// <summary>Splits on commas as Go's <c>lib.SplitString</c>: the empty string gives no names.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The names.</returns>
    public static IReadOnlyList<string> SplitNames(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length == 0 ? [] : text.Split(',');
    }

    private delegate bool NumberParser<TNumber>(string text, out TNumber number);

    private VerbParseResult? TakeNumber<TNumber>(Action<TNumber> store, NumberParser<TNumber> tryParse, string typeName)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (this.AtEnd)
        {
            return VerbParseResult.ReadPastTheEnd(arguments.Count + 1);
        }

        string text = this.Current;
        this.Advance();
        if (!tryParse(text, out TNumber number))
        {
            return this.Error($"could not scan flag \"{text}\" argument \"{text}\" as {typeName}");
        }

        store(number);
        return null;
    }
}
