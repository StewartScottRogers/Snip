using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// What a verb said when it read its arguments: where they end (and, when it was built, its transformer), or that the
/// run stops there with what it printed and the exit code (its help, exit 0, or its error).
/// </summary>
/// <param name="Continues">Whether the run goes on.</param>
/// <param name="End">When it goes on, the index just after the verb's last argument.</param>
/// <param name="Transformer">When the verb was built, its record transformer; <see langword="null"/> while only scanning.</param>
/// <param name="StandardOutput">What the verb printed on standard output (help, <c>put -v</c>'s tree).</param>
/// <param name="StandardError">What the verb wrote on standard error, ending in a newline, or empty.</param>
/// <param name="ExitCode">When the run stops, its exit code.</param>
internal sealed record MillerVerbAnswer(bool Continues, int End, IRecordTransformer? Transformer, string StandardOutput, string StandardError, int ExitCode)
{
    /// <summary>Gets a value indicating whether <c>--no-shell</c> is among the arguments, which keeps the whole run, earlier verbs included, from starting a program.</summary>
    public bool DisablesCommands { get; init; }

    /// <summary>
    /// Gets the type inference that the last of <c>-S</c>, <c>-A</c> and <c>-O</c> among the arguments asks for, which the whole run then has, earlier
    /// verbs included; the default when there is none. <c>put -S</c> and <c>filter -S</c> are flags of their own that change nothing.
    /// </summary>
    public MillerTypeInference TypeInference { get; init; }

    /// <summary>Gets what the colour flags among the arguments ask for, which the whole run then has, earlier verbs included.</summary>
    public MillerVerbColours Colours { get; init; }

    /// <summary>Makes the answer of a verb that took its arguments.</summary>
    /// <param name="end">The index just after its last argument.</param>
    /// <param name="transformer">Its transformer, or <see langword="null"/> while only scanning.</param>
    /// <param name="standardOutput">What it printed.</param>
    /// <param name="standardError">What it warned on standard error.</param>
    /// <returns>The answer.</returns>
    public static MillerVerbAnswer Ran(int end, IRecordTransformer? transformer, string standardOutput = "", string standardError = "") =>
        new(true, end, transformer, standardOutput, Line(standardError), 0);

    /// <summary>Makes the answer of a verb that ends the run.</summary>
    /// <param name="standardOutput">What it printed.</param>
    /// <param name="standardError">What it wrote on standard error; a missing final newline is added.</param>
    /// <param name="exitCode">The exit code.</param>
    /// <returns>The answer.</returns>
    public static MillerVerbAnswer Stopped(string standardOutput, string standardError, int exitCode) =>
        new(false, 0, null, standardOutput, Line(standardError), exitCode);

    /// <summary>Makes the answer of a verb that printed its help and exits 0.</summary>
    /// <param name="usage">The help.</param>
    /// <returns>The answer.</returns>
    public static MillerVerbAnswer Help(string usage) => Stopped(usage, string.Empty, 0);

    /// <summary>Makes the answer of a verb that refused its arguments.</summary>
    /// <param name="message">mlr's message, with or without its final newline.</param>
    /// <param name="exitCode">The exit code: 1, or 2 where mlr panics.</param>
    /// <returns>The answer.</returns>
    public static MillerVerbAnswer Failed(string message, int exitCode = 1) => Stopped(string.Empty, message, exitCode);

    private static string Line(string text) => text.Length == 0 || text.EndsWith('\n') ? text : text + "\n";
}
