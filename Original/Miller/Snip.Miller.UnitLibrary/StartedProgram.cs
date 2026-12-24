using System.Diagnostics.CodeAnalysis;

namespace Snip.Miller;

/// <summary>A program that <see cref="UnixCommandStart"/> or <see cref="WindowsCommandStart"/> started.</summary>
/// <param name="WaitForEnd">Waits no longer than a time for the program to end, and tells whether it has.</param>
/// <param name="ExitCode">Gives the exit code of a program that has ended, or <see langword="null"/> when it is not known.</param>
/// <param name="Stop">Stops the program and every process it started.</param>
[ExcludeFromCodeCoverage(Justification = "Only a real child process has one; Snip.Conformance.Miller.IntegrationTests run it.")]
internal sealed record StartedProgram(Func<TimeSpan, bool> WaitForEnd, Func<int?> ExitCode, Action Stop);
