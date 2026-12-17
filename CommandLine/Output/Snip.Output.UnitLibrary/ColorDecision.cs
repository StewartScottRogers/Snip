namespace Snip.Output;

/// <summary>Decides whether a command colours its output.</summary>
public static class ColorDecision
{
    /// <summary>The environment variable that turns colour off when it is set and not empty (https://no-color.org).</summary>
    public const string NoColorVariable = "NO_COLOR";

    /// <summary>Decides from the colour option, the environment and the terminal whether to colour.</summary>
    /// <param name="mode">The mode the options chose. <see cref="ColorMode.Always"/> and <see cref="ColorMode.Never"/> settle it alone.</param>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is not set.</param>
    /// <param name="isOutputTerminal">Whether the stream the output goes to is a terminal.</param>
    /// <returns><see langword="true"/> to colour the output.</returns>
    public static bool ShouldColor(ColorMode mode, Func<string, string?> readEnvironmentVariable, bool isOutputTerminal)
    {
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);

        return mode switch
        {
            ColorMode.Always => true,
            ColorMode.Never => false,
            _ => isOutputTerminal && string.IsNullOrEmpty(readEnvironmentVariable(NoColorVariable)),
        };
    }
}
