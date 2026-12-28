using System.Text.RegularExpressions;
using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>
/// <c>--trash-command</c> off Windows, as gdu's <c>TrashCommand</c>: <c>/bin/sh</c> reads the configured command, and the
/// item's path reaches it as <c>$1</c> and in <c>GDU_TRASH_PATH</c>, so no name is ever read as shell syntax.
/// </summary>
/// <param name="command">The command as configured.</param>
/// <param name="programs">Starts the shell.</param>
/// <param name="files">The disk.</param>
internal sealed class CommandTrash(string command, IChildProcesses programs, IDeletionFiles files) : ITrash
{
    // Not [GeneratedRegex]: the code it writes is counted by the quality gate.
    private static readonly Regex ItemPathParameter = new(@"\$(?:[1@*]|\{1\})", RegexOptions.CultureInvariant);

    /// <inheritdoc/>
    public TrashResult Move(string path, string name)
    {
        // The path is appended unless the command places it itself.
        string script = ItemPathParameter.IsMatch(command) ? command : command + " \"$@\"";
        ChildProcessRequest request = new("/bin/sh", "-c", script, "gdu", path)
        {
            Variables = new Dictionary<string, string> { ["GDU_TRASH_PATH"] = path },
        };
        return TrashProgram.Run(programs, files, request, command, path);
    }

}
