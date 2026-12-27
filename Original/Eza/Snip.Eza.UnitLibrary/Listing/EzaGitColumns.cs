using Snip.Eza.Git.Repos;
using Snip.Eza.Render;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Rendering;
using Snip.Eza.Settings;
using Snip.Eza.Sorting;

namespace Snip.Eza.Listing;

/// <summary>
/// The long view's git columns for one run. Measured on eza 0.23.5: a listing has the <c>--git</c> column only when the
/// directory listed, or one of the arguments listed together, is in a repository read; the <c>--git-repos</c> column is in every
/// listing of the run or in none (<see cref="EzaGitRepositoryDiscovery.IsOrHoldsRepository"/>).
/// </summary>
/// <param name="settings">The run's settings, whose columns say what was asked for.</param>
/// <param name="repositories">The repositories read.</param>
internal sealed class EzaGitColumns(EzaSettings settings, EzaGitRepositories repositories)
{
    private readonly EzaGitCells cells = new(settings.Render.Colours, settings.Render.Names.OutputIsTerminal);
    private readonly bool asksForStatus = Asks(settings, LongColumn.Git);
    private bool showsRepositories;

    /// <summary>Reads what the columns, and <c>--git-ignore</c>, need of the FILE arguments' repositories.</summary>
    /// <param name="paths">The arguments that could be read.</param>
    public void Open(IReadOnlyList<string> paths)
    {
        showsRepositories = Asks(settings, LongColumn.GitRepo) && paths.Any(repositories.ShowRepositoriesFor);
        if (asksForStatus || settings.Filter.GitIgnore)
        {
            foreach (string path in paths)
            {
                repositories.Add(path);
            }
        }
    }

    /// <summary>Returns the render settings of one listing, without the git columns it does not have.</summary>
    /// <param name="paths">The directory listed, or the arguments listed together.</param>
    /// <returns>The settings.</returns>
    public RenderSettings RenderSettingsFor(IEnumerable<string> paths)
    {
        bool showsStatus = asksForStatus && paths.Any(repositories.Hold);
        return settings.Render with
        {
            Columns = [.. settings.Render.Columns.Where(column => column switch
            {
                LongColumn.Git => showsStatus,
                LongColumn.GitRepo => showsRepositories,
                _ => true,
            })],
        };
    }

    /// <summary>Gives an entry the cells of the columns asked for.</summary>
    /// <param name="listed">The entry to print.</param>
    /// <param name="entry">The entry as the filters saw it.</param>
    /// <param name="path">Its path, as the listing reached it.</param>
    /// <returns>The entry with its git cells.</returns>
    public ListedEntry WithCells(ListedEntry listed, EzaEntry entry, string path)
    {
        ListedEntry result = asksForStatus ? listed with { GitStatus = cells.Status(repositories.StatusOf(path, entry.IsDirectory)) } : listed;
        return showsRepositories ? result with { GitRepository = RepositoryCell(entry, path) } : result;
    }

    private static bool Asks(EzaSettings settings, LongColumn column) =>
        settings.Render.Layout == EntryLayout.Long && settings.Render.Columns.Contains(column);

    // Measured: --git-repos-no-status leaves the state out for a directory only; a file or a link still has both dashes.
    private Render.Grid.GridCell RepositoryCell(EzaEntry entry, string path)
    {
        if (!entry.IsDirectory)
        {
            return cells.StateAndBranch(GitRepositorySummary.NotRepository);
        }

        GitRepositorySummary summary = repositories.SummaryOf(path, settings.GitRepositoryStates);
        return settings.GitRepositoryStates ? cells.StateAndBranch(summary) : cells.Branch(summary);
    }
}
