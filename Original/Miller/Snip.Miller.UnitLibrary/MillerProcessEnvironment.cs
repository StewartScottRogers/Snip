using System.Diagnostics.CodeAnalysis;
using Snip.Miller.Dsl.Evaluator;

namespace Snip.Miller;

/// <summary>
/// The process's own environment variables, which the main flags read (<c>MLRRC</c>, <c>HOME</c>, <c>MLR_OFMT</c>,
/// <c>TZ</c>) and the DSL's <c>ENV</c> reads and changes, as Go's <c>os.Getenv</c> and <c>os.Setenv</c> do.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Reads and changes the real process environment, which tests must not; the command's tests inject their own.")]
internal sealed class MillerProcessEnvironment : IDslEnvironmentVariables
{
    /// <inheritdoc/>
    public string? Get(string name) => Environment.GetEnvironmentVariable(name);

    /// <inheritdoc/>
    public void Set(string name, string value) => Environment.SetEnvironmentVariable(name, value);

    /// <inheritdoc/>
    public void Unset(string name) => Environment.SetEnvironmentVariable(name, null);
}
