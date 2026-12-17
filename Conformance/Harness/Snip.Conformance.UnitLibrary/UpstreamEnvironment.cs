namespace Snip.Conformance;

/// <summary>Reads the variables Set-DifferentialEnvironment sets, one per pinned upstream.</summary>
public static class UpstreamEnvironment
{
    /// <summary>Gets the name of an upstream's variable, such as <c>SNIP_UPSTREAM_FD</c>.</summary>
    /// <param name="upstream">The upstream's key in UpstreamVersions.json, such as <c>fd</c>.</param>
    /// <returns>The variable's name.</returns>
    public static string VariableName(string upstream)
    {
        ArgumentException.ThrowIfNullOrEmpty(upstream);
        return "SNIP_UPSTREAM_" + upstream.ToUpperInvariant();
    }

    /// <summary>Finds an upstream at its pinned release.</summary>
    /// <param name="upstream">The upstream's key in UpstreamVersions.json, such as <c>fd</c>.</param>
    /// <param name="readVariable">Reads an environment variable, normally <see cref="Environment.GetEnvironmentVariable(string)" />.</param>
    /// <returns>
    /// The binary's absolute path (for csvkit, the folder holding its tools), or null when the variable is
    /// unset or empty: the pinned release is not installed, and the test ends Inconclusive.
    /// </returns>
    public static string? Find(string upstream, Func<string, string?> readVariable)
    {
        ArgumentNullException.ThrowIfNull(readVariable);
        string? path = readVariable(VariableName(upstream));
        return string.IsNullOrEmpty(path) ? null : path;
    }
}
