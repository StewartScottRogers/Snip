using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions;

/// <summary>
/// Sends the path of the row under the cursor to the system's clipboard program, as gdu's <c>copySelectedPath</c>: on the
/// <c>/..</c> row the parent's. The program gets the path on its standard input, never as an argument, and no shell. A path with
/// control characters is refused: pasted into a shell, a line break in it would run what follows (ADR-0532).
/// </summary>
/// <param name="isMacOS">Whether this is macOS.</param>
internal sealed class CopyPathAction(bool isMacOS) : IKeyAction
{
    private const string Refused = "Can't copy path to clipboard: ";

    private static readonly ChildProcessRequest PbCopy = new("pbcopy");
    private static readonly ChildProcessRequest Clip = new("clip");
    private static readonly ChildProcessRequest XClip = new("xclip", "-selection", "clipboard");
    private static readonly ChildProcessRequest XSel = new("xsel", "--clipboard", "--input");
    private static readonly ChildProcessRequest WlCopy = new("wl-copy");

    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (SelectedPath(session) is not string path)
        {
            return;
        }

        if (path.Any(char.IsControl))
        {
            session.ShowError(Refused + "the path has control characters");
        }
        else if (FindClipboardProgram(session.Machine) is ChildProcessRequest program)
        {
            Send(session, program with { Input = path, DiscardsOutput = true });
        }
        else
        {
            session.ShowError(Refused + "no clipboard tool found");
        }
    }

    private static string? SelectedPath(TuiSession session)
    {
        int row = session.Browser.SelectedRow;
        if (session.Browser.Current is not DiskItem current || row >= session.Browser.Rows.Count)
        {
            return null;
        }

        // The /.. row is shown only below the top, so the listed directory then has a parent.
        DiskItem item = session.Browser.Rows[row].Item ?? current.Parent!;
        return DiskItemOrder.IsVirtualTop(item) ? DiskItemOrder.VirtualTopName : item.FullPath;
    }

    private static void Send(TuiSession session, ChildProcessRequest request)
    {
        string? failure = session.Machine.ChildProcesses.Run(request).Failure;
        if (failure is null)
        {
            session.ShowMessage(" Path copied to clipboard");
        }
        else
        {
            session.ShowError(Refused + "running clipboard command: " + failure);
        }
    }

    // The first of gdu's programs for this system that PATH has, to be started by the path found.
    private ChildProcessRequest? FindClipboardProgram(TuiMachine machine) => Candidates(machine)
        .Select(candidate => machine.ChildProcesses.Find(candidate.Program) is string found ? candidate with { Program = found } : null)
        .FirstOrDefault(found => found is not null);

    private IReadOnlyList<ChildProcessRequest> Candidates(TuiMachine machine)
    {
        if (machine.IsWindows)
        {
            return [Clip];
        }

        if (isMacOS)
        {
            return [PbCopy];
        }

        return string.IsNullOrEmpty(machine.ReadVariable("WAYLAND_DISPLAY")) ? [XClip, XSel, WlCopy] : [WlCopy, XClip, XSel];
    }
}
