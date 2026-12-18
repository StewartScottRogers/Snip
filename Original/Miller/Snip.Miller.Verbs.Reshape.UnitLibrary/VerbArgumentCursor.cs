namespace Snip.Miller.Verbs.Reshape;

/// <summary>Walks a verb's flags on mlr's command line, as Go's <c>argi</c> does in each verb's parser.</summary>
/// <param name="verb">The verb's name, for messages.</param>
/// <param name="arguments">The whole argument list.</param>
/// <param name="verbIndex">The index of the verb's name.</param>
internal sealed class VerbArgumentCursor(string verb, IReadOnlyList<string> arguments, int verbIndex)
{
    /// <summary>Gets the verb's name.</summary>
    public string Verb { get; } = verb;

    /// <summary>Gets the index of the next argument to read.</summary>
    public int Index { get; private set; } = verbIndex + 1;

    /// <summary>Gets a value indicating whether every argument has been read.</summary>
    public bool AtEnd => this.Index >= arguments.Count;

    /// <summary>Gets the next argument to read.</summary>
    public string Current => arguments[this.Index];

    /// <summary>Moves past the current argument.</summary>
    public void Advance() => this.Index++;

    /// <summary>Takes the value after an option, as Go's <c>VerbGetStringArg</c> does.</summary>
    /// <param name="option">The option, for the message.</param>
    /// <param name="store">Receives the value.</param>
    /// <returns><see langword="null"/>, or mlr's message when the value is missing.</returns>
    public string? TakeValue(string option, Action<string> store)
    {
        if (this.AtEnd)
        {
            return $"mlr {this.Verb}: option \"{option}\" missing argument(s)";
        }

        store(this.Current);
        this.Advance();
        return null;
    }

    /// <summary>Takes the value after an option split on commas, as Go's <c>VerbGetStringArrayArg</c> does (an empty value gives no names).</summary>
    /// <param name="option">The option, for the message.</param>
    /// <param name="store">Receives the names.</param>
    /// <returns><see langword="null"/>, or mlr's message when the value is missing.</returns>
    public string? TakeList(string option, Action<List<string>> store) =>
        this.TakeValue(option, value => store(SplitOnCommas(value)));

    /// <summary>Splits on commas as Go's <c>lib.SplitString</c> does: the empty string gives an empty list.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The pieces.</returns>
    public static List<string> SplitOnCommas(string value) => value.Length == 0 ? [] : [.. value.Split(',')];
}
