using System.Text;
using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Export;

/// <summary>
/// gdu's E: asks for a file name and writes the whole tree there as gdu's JSON export, whichever directory of it is listed.
/// The dialog always starts at <c>export.json</c> and writes the name it shows; gdu writes the name typed into an earlier,
/// closed dialog while it shows <c>export.json</c> (ADR-0548).
/// </summary>
/// <param name="files">Writes the export.</param>
internal sealed class ExportAction(IExportFiles files) : IKeyAction
{
    private const string MultipleRoots = "Export is not supported when multiple directories are scanned";

    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        // Null before there is a tree, as on the disk screen.
        if (session.Browser.Top is not DiskDirectory top)
        {
            return;
        }

        ExportFormPage? form = null;
        form = new ExportFormPage(
            session.Theme,
            name =>
            {
                session.ClosePage(form!);
                Export(session, top, name);
            },
            () => session.ClosePage(form!));
        session.OpenPage(form);
    }

    private void Export(TuiSession session, DiskDirectory top, string name)
    {
        // An export holds exactly one root.
        if (DiskItemOrder.IsVirtualTop(top))
        {
            session.ShowMessage(MultipleRoots);
            return;
        }

        // Written out on the UI's thread, which alone changes the tree; only the file is written beside it.
        byte[] export = Encoding.UTF8.GetBytes(JsonAnalysisWriter.Write(top, JsonExportAttributes.All, session.Machine.Clock));
        ExportingPage progress = new(session.Theme);
        session.OpenPage(progress);
        session.RunBeside(
            () => files.Write(name, export),
            error =>
            {
                session.ClosePage(progress);
                if (error is not null)
                {
                    session.ShowError(error);
                }
            });
    }
}
