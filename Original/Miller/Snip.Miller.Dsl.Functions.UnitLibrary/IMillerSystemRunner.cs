namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// Runs commands for <c>system</c> and <c>exec</c>, and answers <c>hostname</c> and <c>os</c>. Unit tests
/// inject a fake, so no unit test starts a real process.
/// </summary>
public interface IMillerSystemRunner
{
    /// <summary>Gets the host name <c>hostname()</c> gives, or <see langword="null"/> when the system cannot tell.</summary>
    string? HostName { get; }

    /// <summary>Gets the operating system name <c>os()</c> gives, as Go names it (<c>windows</c>, <c>linux</c>, <c>darwin</c>).</summary>
    string OperatingSystemName { get; }

    /// <summary>Gets a value indicating whether <c>--no-shell</c> or <c>MLR_NO_SHELL</c> disabled commands, so that none is asked for and the error says so.</summary>
    bool CommandsAreDisabled => false;

    /// <summary>Runs <paramref name="commandLine"/> through the system shell, as <c>system</c> does.</summary>
    /// <param name="commandLine">The command line.</param>
    /// <returns>The command's standard output, or <see langword="null"/> when it could not run or failed.</returns>
    string? RunShellCommand(string commandLine);

    /// <summary>Runs a program directly, with no shell, as <c>exec</c> does.</summary>
    /// <param name="request">The program, its arguments and its options.</param>
    /// <returns>The program's output, or <see langword="null"/> when it could not run or failed.</returns>
    string? RunProgram(MillerProgramRequest request);
}
