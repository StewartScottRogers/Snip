using System.Globalization;

namespace Snip.Fzf.Render.Sections;

/// <summary>Exactly what the info line shows.</summary>
/// <param name="Found">How many items match.</param>
/// <param name="Count">How many items have been read.</param>
public sealed record FzfInfoView(int Found, int Count)
{
    private const int Complete = 100;

    /// <summary>The most items that may be marked: 0 without <c>--multi</c>, <see cref="int.MaxValue"/> without a limit.</summary>
    public int MultiLimit { get; init; }

    /// <summary>How many items are marked.</summary>
    public int SelectedCount { get; init; }

    /// <summary>Whether sorting is on, when a key toggles it.</summary>
    public FzfSortIndicator Sort { get; init; }

    /// <summary>What is tracked.</summary>
    public FzfTrackIndicator Track { get; init; }

    /// <summary>Whether input is held back until the tracked item is found, which adds <c>*</c> to the tracking sign.</summary>
    public bool IsTrackBlocked { get; init; }

    /// <summary>Whether input has been held back long enough to say so (<c>(..)</c>).</summary>
    public bool IsWaiting { get; init; }

    /// <summary>How far the search is, in percent; shown between 0 and 100.</summary>
    public int ProgressPercent { get; init; }

    /// <summary>Whether items are still being read, which shows the spinner.</summary>
    public bool IsReading { get; init; }

    /// <summary>The input command that failed (<c>FZF_DEFAULT_COMMAND</c> or a <c>reload</c>), or null; shown while there are no items.</summary>
    public string? FailedCommand { get; init; }

    /// <summary>What <c>--info-command</c> printed, colour codes included, shown in place of <see cref="CounterText"/>; null without the option.</summary>
    public string? CommandOutput { get; init; }

    /// <summary>The column an inline counter starts at (<see cref="FzfPaintedInput.EndColumn"/>).</summary>
    public int InputEndColumn { get; init; }

    /// <summary>
    /// fzf's own info text, such as <c>3/10 (2) +S</c>, or <c>[Command failed: ...]</c>: what is drawn without
    /// <c>--info-command</c>, and what that command gets as <c>FZF_INFO</c>.
    /// </summary>
    public string CounterText => FailedCommand is not null && Count == 0
        ? $"[Command failed: {FailedCommand}]"
        : string.Create(CultureInfo.InvariantCulture, $"{Found}/{Math.Max(Found, Count)}{SelectionText}{SortText}{TrackText}{(IsWaiting ? " (..)" : "")}{ProgressText}");

    private string SelectionText => MultiLimit switch
    {
        0 => string.Empty,
        int.MaxValue => string.Create(CultureInfo.InvariantCulture, $" ({SelectedCount})"),
        _ => string.Create(CultureInfo.InvariantCulture, $" ({SelectedCount}/{MultiLimit})"),
    };

    private string SortText => Sort switch
    {
        FzfSortIndicator.Sorted => " +S",
        FzfSortIndicator.Unsorted => " -S",
        _ => string.Empty,
    };

    private string TrackText => Track switch
    {
        FzfTrackIndicator.Global => IsTrackBlocked ? " +T*" : " +T",
        FzfTrackIndicator.Current => IsTrackBlocked ? " +t*" : " +t",
        _ => string.Empty,
    };

    private string ProgressText => ProgressPercent is > 0 and < Complete ? string.Create(CultureInfo.InvariantCulture, $" ({ProgressPercent}%)") : string.Empty;
}
