using Snip.ProgramStart;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// What a request gives <see cref="WindowsSpawn"/>, so that the program gets the command line fzf 0.76.0 gives it: its name as given and
/// each argument as Go writes it, and for <c>cmd</c> fzf's own line alone, which has no name. Starts nothing.
/// </summary>
internal static class FzfWindowsStart
{
    /// <summary>Builds the start.</summary>
    /// <param name="request">The request.</param>
    /// <param name="path">The file <see cref="FzfProgramSearch"/> found.</param>
    /// <returns>The start, whose streams are this process's own where the request passes them on.</returns>
    public static WindowsSpawnRequest For(FzfProcessRequest request, string path)
    {
        Dictionary<string, string> variables = new(StringComparer.OrdinalIgnoreCase);
        foreach ((string name, string value) in request.Environment)
        {
            variables[name] = value;
        }

        FzfCommandLine line = request.CommandLine;
        return new WindowsSpawnRequest(path, line.RawArguments ?? GoWindowsCommandLine.Of([line.Program, .. line.Arguments]))
        {
            AddedVariables = variables,
            LeadsNewProcessGroup = line.NewProcessGroup,
            RedirectsInput = request.StandardInputMode is not (FzfInputMode.Inherit or FzfInputMode.Terminal),
            RedirectsOutput = request.StandardOutput is not (FzfOutputMode.Inherit or FzfOutputMode.InheritOrTerminal),
            RedirectsError = request.StandardError is not (FzfOutputMode.Inherit or FzfOutputMode.InheritOrTerminal),
        };
    }
}
