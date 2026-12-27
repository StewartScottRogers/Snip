using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit;

/// <summary>
/// What CPython does with <c>PYTHONIOENCODING</c> (<c>encoding:errors</c>, either part optional) before any csvkit
/// tool runs: it sets up the standard streams with the encoding, and cannot start with one it does not know. An
/// empty encoding, and any error handler, stop nothing here (ADR-0527).
/// </summary>
internal static class PythonStartupEncoding
{
    /// <summary>
    /// Returns what a run whose <c>PYTHONIOENCODING</c> names an unknown encoding writes to standard error, the last
    /// line of CPython's fatal error; <see langword="null"/> when a tool would start.
    /// </summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when unset.</param>
    /// <returns>The line with its ending, or <see langword="null"/>.</returns>
    internal static string? Refusal(Func<string, string?> readEnvironmentVariable)
    {
        string encoding = (readEnvironmentVariable("PYTHONIOENCODING") ?? string.Empty).Split(':')[0];
        if (encoding.Length == 0)
        {
            return null;
        }

        try
        {
            _ = PythonCodecs.Decode([], encoding);
            return null;
        }
        catch (PythonException error)
        {
            return $"{error.TypeName}: {error.Message}\n";
        }
    }
}
