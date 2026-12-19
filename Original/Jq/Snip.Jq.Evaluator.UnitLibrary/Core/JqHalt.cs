using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// Raised by <c>halt</c> and <c>halt_error</c>: the program stops at once, <c>try</c> does not catch it, and the host
/// writes <see cref="Value"/> to stderr (<see cref="JqMessageText.HaltMessage"/>) and exits with
/// <see cref="ExitCode"/>, reading no further inputs.
/// </summary>
public sealed class JqHalt : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="JqHalt"/> class.
    /// </summary>
    /// <param name="exitCode">The exit code the process ends with.</param>
    /// <param name="message">The value to report on stderr; <c>null</c> reports nothing.</param>
    public JqHalt(int exitCode, JqValue message)
        : base($"jq halted with exit code {exitCode}")
    {
        ArgumentNullException.ThrowIfNull(message);
        ExitCode = exitCode;
        Value = message;
    }

    /// <summary>
    /// Gets the exit code the process ends with: 0 for <c>halt</c>, and for <c>halt_error</c> its argument truncated
    /// to an integer, or 0 when that is not positive or does not fit an integer, as jq-1.8.2's <c>exit(r &gt; 0 ? r : 0)</c>.
    /// </summary>
    public int ExitCode { get; }

    /// <summary>Gets the value to report on stderr: <c>null</c> (nothing) for <c>halt</c>, the input for <c>halt_error</c>.</summary>
    public JqValue Value { get; }
}
