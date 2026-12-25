namespace Snip.Ripgrep.Options.Flags;

/// <summary>A flag's value is invalid; the parser prefixes the message with <c>error parsing flag NAME: </c>.</summary>
/// <param name="message">ripgrep's text for the problem with the value.</param>
internal sealed class RipgrepFlagValueException(string message) : Exception(message)
{
    /// <summary>The line of advice ripgrep writes after the message; <see langword="null"/> for none.</summary>
    public string? Advice { get; init; }
}
