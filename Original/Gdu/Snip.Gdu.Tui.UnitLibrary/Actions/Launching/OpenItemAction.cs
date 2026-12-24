using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Launching;

/// <summary>
/// Hands the selected item to the program that opens files on this system, as gdu's <c>openItem</c>, and does not wait.
/// On Windows that is Explorer, which runs an executable or a script (ADR-0312). An item in a browsed archive is refused: something
/// else may be on the disk at the path gdu gives the program (ADR-0346).
/// </summary>
/// <param name="opener">The program, which gets the item's path as its one argument.</param>
internal sealed class OpenItemAction(string opener) : IKeyAction
{
    /// <summary>gdu's choice of program for a system.</summary>
    /// <param name="isWindows">Whether it is Windows.</param>
    /// <param name="isMacOS">Whether it is macOS.</param>
    public static string OpenerFor(bool isWindows, bool isMacOS) => isWindows ? "explorer" : isMacOS ? "open" : "xdg-open";

    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Options.LaunchingIsDisabled)
        {
            session.ShowMessage(" Opening items is disabled!");
        }
        else if (session.Browser.SelectedItem is DiskItem item)
        {
            string path = item.FullPath;
            string? failure = RefusalOf(item, path, session.Machine) ?? session.Machine.ChildProcesses.Start(new ChildProcessRequest(opener, path)).Failure;
            if (failure is not null)
            {
                session.ShowError("Error opening: " + failure);
            }
        }
    }

    private string? RefusalOf(DiskItem item, string path, TuiMachine machine) =>
        item.LiesInArchive ? $"{path}: it is inside an archive" : RefusalOf(path, machine);

    // gdu checks none of this. A scanned item always passes; an imported export can name anything.
    private string? RefusalOf(string path, TuiMachine machine)
    {
        if (!AbsolutePath.Is(path, machine.IsWindows))
        {
            return $"{path}: not an absolute path";
        }

        if (!machine.IsWindows)
        {
            return null;
        }

        // Explorer splits its command line itself, and cmd.exe would read the path as part of a command.
        return path.AsSpan().ContainsAny('"', '/') ? $"{path}: not a Windows path"
            : machine.ChildProcesses.Find(opener) is string found && IsBatchFile(found) ? $"{found}: a batch file cannot be given a path safely"
            : null;
    }

    private static bool IsBatchFile(string path) =>
        path.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase);
}
