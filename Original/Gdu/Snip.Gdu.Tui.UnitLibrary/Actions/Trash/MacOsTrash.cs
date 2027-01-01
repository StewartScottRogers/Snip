using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>The Finder's trash on macOS, through the system's own <c>/usr/bin/trash</c> (macOS 15 and later), as gdu does.</summary>
/// <param name="programs">Starts it.</param>
/// <param name="files">The disk.</param>
internal sealed class MacOsTrash(IChildProcesses programs, IDeletionFiles files) : ITrash
{
    private const string Program = "/usr/bin/trash";

    /// <inheritdoc/>
    public TrashResult Move(string path, string name) =>
        files.KindOf(Program) == DiskEntryKind.Missing
            ? TrashResult.Failed($"{Program} not found; set trash-command to a trash CLI instead")
            : TrashProgram.Run(programs, files, new ChildProcessRequest(Program, path), Program, path);
}
