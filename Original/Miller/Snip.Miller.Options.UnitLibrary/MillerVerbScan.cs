namespace Snip.Miller.Options;

/// <summary>
/// The answer of a <see cref="MillerVerbScanner"/>: how far a verb's own arguments reach on the
/// command line, or why they cannot be taken.
/// </summary>
/// <param name="Outcome">What happened.</param>
/// <param name="End">For <see cref="MillerVerbScanOutcome.Consumed"/>, the index just after the verb's last argument.</param>
/// <param name="IgnoresInput">Whether the verb reads no input when first in the chain, as <c>seqgen</c>.</param>
/// <param name="ErrorMessage">For <see cref="MillerVerbScanOutcome.Failed"/>, the whole message, such as <c>mlr sort: option "-q" not recognized</c>.</param>
/// <param name="ExitCode">For <see cref="MillerVerbScanOutcome.Exited"/>, the exit code.</param>
public sealed record MillerVerbScan(MillerVerbScanOutcome Outcome, int End, bool IgnoresInput, string? ErrorMessage, int ExitCode)
{
    /// <summary>Makes the answer of a verb that took its arguments.</summary>
    /// <param name="end">The index just after the verb's last argument.</param>
    /// <param name="ignoresInput">Whether the verb reads no input when first in the chain.</param>
    /// <returns>The answer.</returns>
    public static MillerVerbScan Consumed(int end, bool ignoresInput = false) => new(MillerVerbScanOutcome.Consumed, end, ignoresInput, null, 0);

    /// <summary>Makes the answer for a name no verb has.</summary>
    /// <returns>The answer.</returns>
    public static MillerVerbScan NotFound() => new(MillerVerbScanOutcome.NotFound, 0, false, null, 0);

    /// <summary>Makes the answer of a verb that rejected its arguments.</summary>
    /// <param name="errorMessage">The whole message.</param>
    /// <returns>The answer.</returns>
    public static MillerVerbScan Failed(string errorMessage) => new(MillerVerbScanOutcome.Failed, 0, false, errorMessage, 1);

    /// <summary>Makes the answer of a verb that printed its help and asks to exit.</summary>
    /// <param name="exitCode">The exit code.</param>
    /// <returns>The answer.</returns>
    public static MillerVerbScan Exited(int exitCode) => new(MillerVerbScanOutcome.Exited, 0, false, null, exitCode);
}
