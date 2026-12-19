using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// What jq's C builtins read from and write to the process running the program: the environment <c>env</c> gives,
/// the input <c>input_filename</c> and <c>input_line_number</c> describe, and the standard error <c>debug</c> and
/// <c>stderr</c> write to.
/// </summary>
public interface IJqProcessHost
{
    /// <summary>Gets the object <c>env</c> gives: every environment variable by name.</summary>
    JqObject Environment { get; }

    /// <summary>Gets the name of the file the current input was read from, or <c>null</c> when there is none.</summary>
    JqValue CurrentFileName { get; }

    /// <summary>Gets the number of newlines read so far from the current input file, which <c>input_line_number</c> gives.</summary>
    int CurrentLine { get; }

    /// <summary>
    /// Writes the message <c>debug</c> was given, which jq writes to stderr as <c>["DEBUG:",message]</c>
    /// (<see cref="JqMessageText.Debug"/>).
    /// </summary>
    /// <param name="message">The value <c>debug</c> received.</param>
    void WriteDebug(JqValue message);

    /// <summary>
    /// Writes the message <c>stderr</c> was given: a string as it is, any other value as compact JSON, with no newline
    /// (<see cref="JqMessageText.Stderr"/>).
    /// </summary>
    /// <param name="message">The value <c>stderr</c> received.</param>
    void WriteStderr(JqValue message);
}
