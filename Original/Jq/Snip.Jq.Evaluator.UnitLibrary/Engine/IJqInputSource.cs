using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The inputs the host has not yet given the program, which <c>input</c> and <c>inputs</c> read.
/// </summary>
public interface IJqInputSource
{
    /// <summary>
    /// Reads the next input.
    /// </summary>
    /// <param name="value">The input, when one is left.</param>
    /// <returns>Whether one was left.</returns>
    bool TryReadNext([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqValue? value);
}
