using Snip.ProgramStart;

namespace Snip.Gdu.Tui.Processes;

/// <summary>
/// What a request is started with: the file found, and apart from it the program's name as given and the arguments, as gdu gives them on
/// every system. Starts nothing.
/// </summary>
internal static class ChildStart
{
    /// <summary>Builds the start, with this process's own streams.</summary>
    /// <param name="request">The request.</param>
    /// <param name="path">The file the search found.</param>
    /// <param name="isWindows">Whether to follow Windows, where the words are one command line, written as Go writes it.</param>
    /// <returns>The start.</returns>
    public static PreparedStart For(ChildProcessRequest request, string path, bool isWindows)
    {
        IReadOnlyList<string> words = [request.Program, .. request.Arguments];
        return isWindows
            ? new PreparedStart(null, new WindowsSpawnRequest(path, GoWindowsCommandLine.Of(words)) { AddedVariables = request.Variables })
            : new PreparedStart(new UnixSpawnRequest(path, words, UnixSpawnRequest.VariablesOfThisProcess(request.Variables)) { BlocksNoSignal = true }, null);
    }
}
