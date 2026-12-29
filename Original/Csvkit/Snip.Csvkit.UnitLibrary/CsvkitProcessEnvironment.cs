using System.Diagnostics.CodeAnalysis;
using Snip.Command.Abstractions;
using Snip.Csvkit.Arguments.Input;
using Snip.UserSettings;

namespace Snip.Csvkit;

/// <summary>
/// The surroundings a csvkit tool reads in a real run: the process's environment variables, the real file system,
/// and whether the invocation's standard input and output are the process's own console streams and a terminal.
/// Only the <c>snip</c> executable passes the console's streams; the .NET API and the MCP server pass their own,
/// which are never a terminal, save that a host whose caller gave no standard input counts as one (ADR-0584).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Reads the real console, environment and disk, which the test host redirects; the command's tests inject their own surroundings.")]
internal static class CsvkitProcessEnvironment
{
    /// <summary>Returns the surroundings of one invocation.</summary>
    /// <param name="invocation">The invocation.</param>
    /// <returns>The environment, with the terminal's width left unknown (0) so argparse reads <c>COLUMNS</c> or its default.</returns>
    public static CsvkitToolEnvironment For(SnipInvocation invocation) => new(
        UserSettingsGate.ReadVariable,
        invocation.Input is NoStandardInputReader || (ReferenceEquals(invocation.Input, Console.In) && !Console.IsInputRedirected),
        ReferenceEquals(invocation.Output, Console.Out) && !Console.IsOutputRedirected,
        0,
        PythonFileOpening.OpenForReading);
}
