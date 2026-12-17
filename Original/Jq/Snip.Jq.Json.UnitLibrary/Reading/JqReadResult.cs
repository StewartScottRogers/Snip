using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>One step of reading: a value, a parse error, a need for more input or the end.</summary>
public sealed class JqReadResult
{
    private JqReadResult(JqReadOutcome outcome, JqValue? value, string? errorMessage)
    {
        Outcome = outcome;
        Value = value;
        ErrorMessage = errorMessage;
    }

    /// <summary>Gets the result that says more input is needed.</summary>
    public static JqReadResult NeedInput { get; } = new(JqReadOutcome.NeedInput, null, null);

    /// <summary>Gets the result that says the input has ended.</summary>
    public static JqReadResult End { get; } = new(JqReadOutcome.End, null, null);

    /// <summary>Gets what this step gave.</summary>
    public JqReadOutcome Outcome { get; }

    /// <summary>Gets the value read, when <see cref="Outcome"/> is <see cref="JqReadOutcome.Value"/>.</summary>
    public JqValue? Value { get; }

    /// <summary>
    /// Gets the parse error message without jq's <c>jq: parse error: </c> prefix, such as
    /// <c>Unfinished JSON term at EOF at line 1, column 3</c>, when <see cref="Outcome"/> is <see cref="JqReadOutcome.Error"/>.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>Makes the result for a value read.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The result.</returns>
    public static JqReadResult FromValue(JqValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new JqReadResult(JqReadOutcome.Value, value, null);
    }

    /// <summary>Makes the result for a parse error.</summary>
    /// <param name="message">The message, without jq's prefix.</param>
    /// <returns>The result.</returns>
    public static JqReadResult FromError(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return new JqReadResult(JqReadOutcome.Error, null, message);
    }
}
