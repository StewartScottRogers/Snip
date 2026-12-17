namespace Snip.Output;

/// <summary>
/// Decides whether a command writes colour, from its <c>--color</c> choice, the environment and
/// whether standard output is a terminal. The environment and the terminal check are injected, so
/// the decision reads no ambient state (ADR-0021).
/// </summary>
/// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is not set.</param>
/// <param name="outputIsTerminal">Returns whether standard output is an interactive terminal.</param>
public sealed class ColorDecision(Func<string, string?> readEnvironmentVariable, Func<bool> outputIsTerminal)
{
    /// <summary>The environment variable that turns colour off under <see cref="ColorChoice.Auto"/> when it is set, to any value.</summary>
    public const string NoColorVariable = "NO_COLOR";

    /// <summary>Decides whether to colour.</summary>
    /// <param name="choice">The <c>--color</c> choice.</param>
    /// <returns>
    /// <see langword="true"/> for <see cref="ColorChoice.Always"/>; <see langword="false"/> for
    /// <see cref="ColorChoice.Never"/>; for <see cref="ColorChoice.Auto"/>, whether <c>NO_COLOR</c>
    /// is unset and standard output is a terminal.
    /// </returns>
    public bool UseColor(ColorChoice choice) => choice switch
    {
        ColorChoice.Always => true,
        ColorChoice.Never => false,
        _ => readEnvironmentVariable(NoColorVariable) is null && outputIsTerminal(),
    };
}
