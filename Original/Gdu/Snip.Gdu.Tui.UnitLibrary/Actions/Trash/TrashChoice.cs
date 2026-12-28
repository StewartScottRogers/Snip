using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Tui.Actions.Deletion;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>Chooses how <c>D</c> moves to the trash, as gdu does: by the system and <c>--trash-command</c>.</summary>
/// <param name="files">The disk.</param>
/// <param name="desktopFiles">The disk the FreeDesktop trash works on.</param>
/// <param name="isMacOs">Whether this is macOS.</param>
internal sealed class TrashChoice(IDeletionFiles files, Func<ITrashFiles> desktopFiles, bool isMacOs)
{
    /// <summary>The choice on this machine.</summary>
    [ExcludeFromCodeCoverage(Justification = "Only names the operating system's own functions; the tests give fakes.")]
    public static TrashChoice ForThisMachine() => new(DeletionFiles.ForThisMachine(), () => new UnixTrashFiles(), OperatingSystem.IsMacOS());

    /// <summary>The trash of one run of the UI.</summary>
    /// <param name="session">The UI.</param>
    public ITrash For(TuiSession session)
    {
        TuiMachine machine = session.Machine;
        string command = session.Options.TrashCommand;
        if (files.IsWindows)
        {
            return new UnsupportedTrash(command.Length > 0 ? "trash command is not supported on Windows" : "move to trash is not supported on Windows");
        }

        if (command.Length > 0)
        {
            return new CommandTrash(command, machine.ChildProcesses, files);
        }

        return isMacOs
            ? new MacOsTrash(machine.ChildProcesses, files)
            : new FreeDesktopTrash(desktopFiles(), machine.ReadVariable, machine.Clock);
    }
}
