using System.Globalization;

namespace Snip.Miller.Verbs.Stats.Parsing;

/// <summary>
/// Walks a verb's flags on mlr's command line as Miller's <c>cli.VerbGet*Arg</c> helpers do, with
/// their error messages.
/// </summary>
internal sealed class VerbArgumentCursor
{
    private readonly IReadOnlyList<string> arguments;

    /// <summary>Initializes a new instance of the <see cref="VerbArgumentCursor"/> class, just after the verb's name.</summary>
    /// <param name="arguments">mlr's arguments.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    public VerbArgumentCursor(IReadOnlyList<string> arguments, int verbIndex)
    {
        this.arguments = arguments;
        this.Verb = arguments[verbIndex];
        this.Index = verbIndex + 1;
    }

    /// <summary>Gets the verb's name as given.</summary>
    public string Verb { get; }

    /// <summary>Gets the index of the next argument.</summary>
    public int Index { get; private set; }

    /// <summary>Takes the next flag: an argument starting with <c>-</c> other than <c>--</c>.</summary>
    /// <param name="flag">The flag taken.</param>
    /// <returns><see langword="false"/> at the end of the flags.</returns>
    public bool TryTakeFlag(out string flag)
    {
        flag = string.Empty;
        if (this.Index >= this.arguments.Count)
        {
            return false;
        }

        string argument = this.arguments[this.Index];
        if (!argument.StartsWith('-') || argument == "--")
        {
            return false;
        }

        flag = argument;
        this.Index++;
        return true;
    }

    /// <summary>Reads a flag's value.</summary>
    /// <param name="flag">The flag the value belongs to.</param>
    /// <returns>The value.</returns>
    public string ReadString(string flag)
    {
        if (this.Index >= this.arguments.Count)
        {
            throw new VerbFlagException($"mlr {this.Verb}: option \"{flag}\" missing argument(s)");
        }

        return this.arguments[this.Index++];
    }

    /// <summary>Reads a flag's value as a comma-separated list; an empty value is an empty list.</summary>
    /// <param name="flag">The flag the value belongs to.</param>
    /// <returns>The list.</returns>
    public IReadOnlyList<string> ReadStringList(string flag)
    {
        string value = this.ReadString(flag);
        return value.Length == 0 ? [] : value.Split(',');
    }

    /// <summary>
    /// Reads a flag's value as a decimal int. As in Go, a missing value is an index-out-of-range
    /// panic (exit 2), and the message for a bad value names the value twice.
    /// </summary>
    /// <param name="flag">The flag the value belongs to.</param>
    /// <returns>The int.</returns>
    public long ReadInt(string flag)
    {
        if (this.Index >= this.arguments.Count)
        {
            throw new VerbFlagException($"panic: runtime error: index out of range [{this.Index}] with length {this.arguments.Count}", 2);
        }

        string value = this.ReadString(flag);
        if (!long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long parsed))
        {
            throw new VerbFlagException($"mlr {this.Verb}: could not scan flag \"{value}\" argument \"{value}\" as int");
        }

        return parsed;
    }

    /// <summary>Makes the message mlr gives for a flag the verb does not have.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>The exception to throw.</returns>
    public VerbFlagException NotRecognized(string flag) => new($"mlr {this.Verb}: option \"{flag}\" not recognized");

    /// <summary>Makes an exception with a message prefixed <c>mlr {verb}: </c>, as Go's <c>cli.VerbErrorf</c>.</summary>
    /// <param name="message">The rest of the message.</param>
    /// <returns>The exception to throw.</returns>
    public VerbFlagException Error(string message) => new($"mlr {this.Verb}: {message}");
}
