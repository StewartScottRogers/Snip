using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Filter;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Source.Commands;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// The finder's candidates: what has been read, what searches see of it, and how far reading is, as fzf 0.76.0's
/// coordinator keeps them (<c>src/core.go</c>). Records are added as they arrive; searches see them after <see cref="Refresh"/>.
/// </summary>
/// <param name="settings">How records become items, until <see cref="Change"/>.</param>
internal sealed class FzfCandidates(FzfFilterSettings settings) : IFzfSourceProgress
{
    private readonly HashSet<int> excluded = [];
    private FzfItemStore store = new(settings);
    private bool isClearedForReload;
    private bool isChanged;

    /// <summary>Gets how records become items now.</summary>
    public FzfFilterSettings Settings { get; private set; } = settings;

    /// <inheritdoc/>
    public bool IsReading { get; private set; } = true;

    /// <summary>Gets a value indicating whether reading ended and the results that show it have not come yet; the <c>load</c> event waits for them.</summary>
    public bool IsLoadPending { get; private set; }

    /// <summary>Gets the source command's text when it failed, or <see langword="null"/>.</summary>
    public string? FailedCommand { get; private set; }

    /// <summary>Gets the items searches see, without the excluded ones.</summary>
    public FzfItemSnapshot Snapshot { get; private set; } = new FzfItemStore(settings).Snapshot();

    /// <summary>Gets the same items with the excluded ones, which <c>--raw</c> still lists.</summary>
    public FzfItemSnapshot WithExcluded { get; private set; } = new FzfItemStore(settings).Snapshot();

    /// <summary>Gets the revision of <see cref="Snapshot"/>: a new major one when a reload replaced the items, a new minor one when some were dropped or what is searched in them changed.</summary>
    public FzfRevision Revision { get; private set; }

    /// <summary>Gets how many candidates the counter shows: every record kept, less the header lines.</summary>
    public int Count => Math.Max(0, Math.Min(Snapshot.ReadCount, Settings.Tail ?? int.MaxValue) - Settings.HeaderLines);

    /// <summary>Gets the index of the first candidate <c>--tail</c> has kept.</summary>
    private int FirstKeptIndex { get; set; } = settings.HeaderLines;

    /// <summary>Adds what a source sent.</summary>
    /// <param name="update">The update.</param>
    public void Apply(FzfCandidateUpdate update)
    {
        if (update.ReplacesItems && !isClearedForReload)
        {
            Clear();
        }

        isClearedForReload = false;
        foreach (IReadOnlyList<byte[]> chunk in update.Chunks)
        {
            store.AppendChunk(chunk);
        }

        if (update.EndsCommand)
        {
            IsReading = false;
            IsLoadPending = true;
            FailedCommand = update.FailedCommand;
        }
    }

    /// <summary>Shows searches what has been added, dropped and excluded since the last call.</summary>
    public void Refresh()
    {
        FzfItemSnapshot kept = store.Snapshot();
        int firstKeptIndex = kept.Candidates.Count > 0 ? kept.Candidates[0].Index : Settings.HeaderLines;
        if (firstKeptIndex != FirstKeptIndex || isChanged)
        {
            Revision = Revision.NextMinor();
        }

        FirstKeptIndex = firstKeptIndex;
        WithExcluded = kept;
        isChanged = false;
        Snapshot = excluded.Count == 0 ? kept : kept with { Candidates = [.. kept.Candidates.Where(item => !excluded.Contains(item.Index))] };
    }

    /// <summary>Tells that a <c>reload</c> or <c>reload-sync</c> starts. A plain reload drops the items at once, so that a query typed before its first record lists nothing.</summary>
    /// <param name="keepsItems">Whether the old items stay until the new ones are complete (<c>reload-sync</c>).</param>
    public void BeginReload(bool keepsItems)
    {
        IsReading = true;
        FailedCommand = null;
        if (!keepsItems)
        {
            Clear();
            isClearedForReload = true;
        }
    }

    /// <summary>Forgets that the source command failed, so the counter no longer says so.</summary>
    public void ForgetFailedCommand() => FailedCommand = null;

    /// <summary>Takes the pending <c>load</c> event.</summary>
    public void TakeLoad() => IsLoadPending = false;

    /// <summary>Leaves items out from the next refresh on, until a reload.</summary>
    /// <param name="itemIndexes">The items' indexes.</param>
    public void Exclude(IReadOnlyList<int> itemIndexes)
    {
        excluded.UnionWith(itemIndexes);
        isChanged = true;
    }

    /// <summary>Changes how records become items, those already read included (<c>change-header-lines</c>, <c>change-with-nth</c>).</summary>
    /// <param name="changed">The settings from the next refresh on.</param>
    public void Change(FzfFilterSettings changed)
    {
        Settings = changed;
        store.Change(changed);
        BeginRevision();
    }

    /// <summary>Gives the items a new revision at the next refresh, because what is searched in them changed (<c>change-nth</c>).</summary>
    public void BeginRevision() => isChanged = true;

    /// <summary>Puts right the first kept index of a result searched without the excluded items, which would otherwise drop marks.</summary>
    /// <param name="result">The result.</param>
    /// <returns>The result to show.</returns>
    public FzfMatchResult WithFirstKeptIndex(FzfMatchResult result) => excluded.Count == 0 ? result : result with { FirstKeptIndex = FirstKeptIndex };

    private void Clear()
    {
        store = new FzfItemStore(Settings);
        excluded.Clear();
        FirstKeptIndex = Settings.HeaderLines;
        Revision = Revision.NextMajor();
    }
}
