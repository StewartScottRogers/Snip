using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Sections;

namespace Snip.Fzf.Finder.Loop;

/// <summary>What the screen shows at one moment, apart from how it looks (<see cref="FzfFinderLook"/>).</summary>
/// <param name="Input">The query and its cursor.</param>
/// <param name="Info">The counters.</param>
/// <param name="List">The visible results.</param>
/// <param name="Header">The header text and lines.</param>
/// <param name="ShowsCursor">Whether the terminal's cursor is shown in the query.</param>
internal sealed record FzfFinderView(FzfInputView Input, FzfInfoView Info, FzfAdvancedListView List, FzfHeaderView Header, bool ShowsCursor);
