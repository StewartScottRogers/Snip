using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>
/// Processes that start no program, which a run uses once <c>--no-shell</c> or <c>MLR_NO_SHELL</c> disabled commands:
/// <c>system</c> and <c>exec</c> give <c>(error)</c>, a <c>| command</c> or <c>tee -p</c> stops the run
/// with mlr 6.24.0's message, and an input of <c>--prepipe</c> does not open.
/// The host and operating system names, which need no program, still answer.
/// </summary>
/// <param name="processes">The processes the names come from.</param>
internal sealed class CommandRefusingProcesses(IMillerProcesses processes) : IMillerProcesses
{
    private static readonly HashSet<string> DisablingValues = new(StringComparer.Ordinal) { "1", "true", "True", "TRUE", "yes", "Yes", "YES" };

    /// <inheritdoc/>
    public string? HostName => processes.HostName;

    /// <inheritdoc/>
    public string OperatingSystemName => processes.OperatingSystemName;

    /// <inheritdoc/>
    public bool CommandsAreDisabled => true;

    /// <inheritdoc/>
    public bool ShellIsCmd => processes.ShellIsCmd;

    /// <summary>Tells whether the value of <c>MLR_NO_SHELL</c> disables commands, as mlr's <c>IsTruthyEnvValue</c> does: any other value, such as <c>on</c>, does not.</summary>
    /// <param name="value">The variable's value, or <see langword="null"/> when it is not set.</param>
    /// <returns>Whether commands are disabled.</returns>
    public static bool IsAskedForBy(string? value) => value is not null && DisablingValues.Contains(value);

    /// <inheritdoc/>
    public string? RunShellCommand(string commandLine) => null;

    /// <inheritdoc/>
    public string? RunProgram(MillerProgramRequest request) => null;

    /// <inheritdoc/>
    public TextWriter Start(string command) => throw new IOException("piped redirects are disabled by --no-shell / MLR_NO_SHELL");

    /// <inheritdoc/>
    public Stream StartReading(string command, string? inputFile, TextReader standardInput) =>
        throw new IOException("--prepipe/--prepipex are disabled by --no-shell / MLR_NO_SHELL");

    /// <inheritdoc/>
    public void EndCommands(CancellationToken cancellation) => processes.EndCommands(cancellation);
}
