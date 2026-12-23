using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// Raised by <c>halt</c> and <c>halt_error</c>: the program stops at once, <c>try</c> does not catch it, and the host
/// writes <see cref="Value"/> to stderr (<see cref="JqMessageText.HaltMessage"/>) and exits with the code it derives
/// from <see cref="Code"/>, reading no further inputs.
/// </summary>
public sealed class JqHalt : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="JqHalt"/> class.
    /// </summary>
    /// <param name="code">The code the program halted with, which may be negative.</param>
    /// <param name="message">The value to report on stderr; <c>null</c> reports nothing.</param>
    public JqHalt(int code, JqValue message)
        : base($"jq halted with code {code}")
    {
        ArgumentNullException.ThrowIfNull(message);
        Code = code;
        Value = message;
    }

    /// <summary>
    /// Gets the code the program halted with: 0 for <c>halt</c>, and for <c>halt_error</c> its argument truncated to an
    /// integer, its sign kept. It is not yet the exit code: jq-1.8.2 exits with its absolute value under <c>-e</c>, and
    /// without <c>-e</c> with 0 when it is negative.
    /// </summary>
    public int Code { get; }

    /// <summary>Gets the value to report on stderr: <c>null</c> (nothing) for <c>halt</c>, the input for <c>halt_error</c>.</summary>
    public JqValue Value { get; }
}
