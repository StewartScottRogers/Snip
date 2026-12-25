using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// The text jq-1.8.2's <c>main.c</c> writes to stderr for <c>debug</c>, <c>stderr</c> and <c>halt_error</c>, as
/// measured byte for byte. Each takes the newline to write: CR LF for jq's Windows build, whose stderr is in text mode
/// and so also turns each LF inside a raw string into CR LF, and LF elsewhere.
/// </summary>
public static class JqMessageText
{
    private static readonly JqString DebugPrefix = new("DEBUG:");

    /// <summary>
    /// Gets the line <c>debug</c> writes: <c>["DEBUG:",message]</c> dumped with the output options less pretty
    /// printing (so <c>-S</c>, <c>-a</c> and <c>-C</c> apply), then a newline.
    /// </summary>
    /// <param name="message">The value <c>debug</c> received.</param>
    /// <param name="options">The options the host dumps its outputs with.</param>
    /// <param name="newline">The newline to write.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The text.</returns>
    public static string Debug(JqValue message, JqDumpOptions options, string newline, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(newline);
        return JqValueDumper.Dump(new JqArray([DebugPrefix, message]), options with { Pretty = false }, cancellation) + newline;
    }

    /// <summary>
    /// Gets the text <c>stderr</c> writes: a string as it is, any other value as compact JSON, and no newline after.
    /// </summary>
    /// <param name="message">The value <c>stderr</c> received.</param>
    /// <param name="newline">The newline each LF in a string becomes.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The text.</returns>
    public static string Stderr(JqValue message, string newline, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(newline);
        return message is JqString text ? text.Value.Replace("\n", newline, StringComparison.Ordinal) : JqValueText.ToJson(message, cancellation);
    }

    /// <summary>
    /// Gets the text a halt writes: nothing for <c>null</c>, a string as it is with no newline added, and any other
    /// value as compact JSON and a newline.
    /// </summary>
    /// <param name="halt">The halt.</param>
    /// <param name="newline">The newline to write.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The text.</returns>
    public static string HaltMessage(JqHalt halt, string newline, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(halt);
        ArgumentNullException.ThrowIfNull(newline);
        return halt.Value.Kind == JqValueKind.Null ? string.Empty
            : halt.Value is JqString ? Stderr(halt.Value, newline, cancellation)
            : JqValueText.ToJson(halt.Value, cancellation) + newline;
    }
}
