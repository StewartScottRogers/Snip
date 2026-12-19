namespace Snip.Fzf.Process.Templates;

/// <summary>A finder state set by each test.</summary>
internal sealed class FakePlaceholderState : IFzfPlaceholderState
{
    /// <summary>The lines of the measured fixture, in input order.</summary>
    public static readonly IReadOnlyList<IFzfPlaceholderItem> Fixture =
    [
        new FakePlaceholderItem(0, "  alpha  beta gamma  "),
        new FakePlaceholderItem(1, "one:two:three:"),
        new FakePlaceholderItem(2, "it's \"quoted\" $x \\back"),
        new FakePlaceholderItem(3, "x;y::z;"),
    ];

    public string Query { get; init; } = string.Empty;

    public string Prompt { get; init; } = "> ";

    public string LastActionName { get; init; } = "position";

    public IFzfPlaceholderItem? CurrentItem { get; init; }

    public IReadOnlyList<IFzfPlaceholderItem> SelectedItems { get; init; } = [];

    public IReadOnlyList<IFzfPlaceholderItem> MatchedItems { get; init; } = Fixture;

    /// <summary>The fixture with the cursor on the line at <paramref name="index"/>.</summary>
    public static FakePlaceholderState At(int index) => new() { CurrentItem = Fixture[index] };

    /// <summary>The fixture filtered to nothing by the query <c>zzz</c>.</summary>
    public static FakePlaceholderState NoMatch() => new() { Query = "zzz", MatchedItems = [] };
}
