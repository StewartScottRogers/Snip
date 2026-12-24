using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>Shows the content of the selected file, as gdu's <c>showFile</c>. It does nothing on a directory.</summary>
/// <param name="files">Opens the file.</param>
internal sealed class ViewFileAction(IViewedFiles files) : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Browser.ListsArchive)
        {
            session.ShowError("Viewing content is not supported in archives");
        }
        else if (session.Options.ViewingIsDisabled)
        {
            session.ShowMessage(" Viewing files is disabled!");
        }
        else if (session.Browser.SelectedItem is DiskFile file)
        {
            new FileViewPage(session, files, file.FullPath).Open();
        }
    }
}
