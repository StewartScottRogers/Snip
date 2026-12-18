namespace Snip.Miller.Verbs.Stats.Parsing;

/// <summary>Thrown while a verb's flags are parsed, carrying the message and exit code mlr 6.24.0 gives.</summary>
/// <param name="message">Miller's message, without its final line feed.</param>
/// <param name="exitCode">Miller's exit code: 1, or 2 where Go panics.</param>
internal sealed class VerbFlagException(string message, int exitCode = 1) : Exception(message)
{
    /// <summary>Gets Miller's exit code.</summary>
    public int ExitCode { get; } = exitCode;

    /// <summary>Throws with mlr's message unless a condition holds.</summary>
    /// <param name="condition">What must hold.</param>
    /// <param name="message">Miller's message when it does not.</param>
    /// <exception cref="VerbFlagException"><paramref name="condition"/> is false.</exception>
    public static void ThrowUnless(bool condition, string message)
    {
        if (!condition)
        {
            throw new VerbFlagException(message);
        }
    }

    /// <summary>Throws mlr's <c>accumulator "..." not found</c> for the first name a verb does not know.</summary>
    /// <param name="verb">The verb's name.</param>
    /// <param name="accumulatorNames">The names given.</param>
    /// <param name="isKnown">Whether the verb knows a name.</param>
    /// <exception cref="VerbFlagException">A name is not known.</exception>
    public static void ThrowUnlessKnown(string verb, IEnumerable<string> accumulatorNames, Func<string, bool> isKnown)
    {
        string? unknown = accumulatorNames.FirstOrDefault(name => !isKnown(name));
        ThrowUnless(unknown is null, $"mlr {verb}: accumulator \"{unknown}\" not found");
    }
}
