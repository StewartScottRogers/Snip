using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Loading;

/// <summary>
/// gdu's preview of a running scan: a listing of a copy of what was found when Tab was pressed. The keys move and sort in it
/// and show the help; no key deletes, writes or starts anything, and Tab or Esc leave it. It does not follow the scan.
/// </summary>
internal sealed class ScanPreview
{
    // As gdu writes it after the path, tags and all.
    private const string PathNote = "  [::b][yellow]scanning… (preview, Tab to resume)";

    private readonly TuiSession session;
    private readonly DirectoryBrowser browser;
    private readonly ListingView view;

    /// <summary>Initializes a new instance of the <see cref="ScanPreview"/> class, shown and listing its top.</summary>
    /// <param name="session">The UI. Its listing keeps the order and columns chosen here, and loses its marks, as gdu's does.</param>
    /// <param name="found">A copy of what the scan has found, which is the preview's own.</param>
    public ScanPreview(TuiSession session, DiskDirectory found)
    {
        this.session = session;
        DirectoryBrowser listed = session.Browser;
        browser = new DirectoryBrowser(new DiskItemOrder(session.Options.DirectorySeparator), listed.Columns)
        {
            CollapsedNameSeparator = listed.CollapsedNameSeparator,
            ListsParentRowAtTop = found.FullPath != listed.Top?.FullPath,
        };
        browser.StartSortedBy(listed.SortName, OrderName(listed.SortOrder));
        browser.Show(found);
        view = new ListingView(session.Options, session.Theme, browser, disks: null);
        listed.MarkedItems.Clear();
    }

    /// <summary>Gets a value indicating whether the preview has the screen and the keys.</summary>
    public bool IsShown { get; private set; } = true;

    /// <summary>Gets the path of the directory the preview listed last.</summary>
    public string ShownPath => browser.CurrentPath;

    /// <summary>Draws the listing over the whole screen.</summary>
    /// <param name="screen">The frame.</param>
    public void Draw(ScreenBuffer screen)
    {
        screen.Fill(new ScreenArea(0, 0, screen.Rows, screen.Columns), ScreenCell.Space(default));
        view.Draw(screen, ListingView.HeaderText, PathNote);
    }

    /// <summary>Takes a key while the preview is shown.</summary>
    /// <param name="key">The key.</param>
    /// <returns>False for q, Q and Ctrl+C, which quit or stop as during the progress; true for every other, which goes no further.</returns>
    public bool Press(KeyPress key)
    {
        if (IsLeftToTheUi(key))
        {
            return false;
        }

        if (key.Kind is KeyKind.Tab or KeyKind.Escape)
        {
            IsShown = false;
        }
        else if (!Navigate(key))
        {
            Choose(key.Character);
        }

        return true;
    }

    private static bool IsLeftToTheUi(KeyPress key) => key.Kind == KeyKind.Interrupt || "qQ".Contains(key.Character);

    private bool Navigate(KeyPress key)
    {
        switch (key)
        {
            case { Kind: KeyKind.Left } or { Character: 'h' }:
                GoUp();
                break;
            case { Kind: KeyKind.Right } or { Character: 'l' }:
                OpenSelectedDirectory();
                break;
            case { Kind: KeyKind.Enter }:
                browser.OpenSelected();
                break;
            default:
                browser.Move(MovementKeys.Of(key));
                return false;
        }

        return true;
    }

    // Left of the top leaves the preview.
    private void GoUp()
    {
        if (browser.IsAtTop)
        {
            IsShown = false;
        }
        else
        {
            browser.OpenParent();
        }
    }

    // Unlike Enter, the right arrow does not go up from the /.. row.
    private void OpenSelectedDirectory()
    {
        if (browser.SelectedItem is not null)
        {
            browser.OpenSelected();
        }
    }

    // The help, the order and the columns. The actions change the UI's own listing, which the preview's then follows.
    private void Choose(char key)
    {
        if (key == '?')
        {
            ShowHelp();
        }
        else if ("aBcm".Contains(key))
        {
            KeyActionCatalogue.Find(key)!.Run(session);
            browser.ChangeColumns(session.Browser.Columns);
        }
        else if ("nsCM".Contains(key))
        {
            SortAsTheListing(key);
        }
    }

    // As in gdu, sorting selects the first row.
    private void SortAsTheListing(char key)
    {
        KeyActionCatalogue.Find(key)!.Run(session);
        browser.StartSortedBy(session.Browser.SortName, OrderName(session.Browser.SortOrder));
        browser.ListAgain();
        browser.Move(Movement.First);
    }

    private void ShowHelp()
    {
        HelpBox? help = null;
        help = new HelpBox(session.Theme, session.Options, () => session.ClosePage(help!));
        session.OpenPage(help);
    }

    private static string OrderName(DiskSortOrder order) => order == DiskSortOrder.Ascending ? "asc" : "desc";
}
