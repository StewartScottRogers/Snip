namespace Snip.Fzf.Render.Theme;

/// <summary>
/// Which list text drops its own <c>--ansi</c> colours and attributes because its <c>--color</c> element holds <c>strip</c>
/// (fzf's <c>ShouldStripColors</c>), after inheritance: <c>fg:strip</c> strips the current and the selected lines too.
/// </summary>
/// <param name="ListText">The text of a list line.</param>
/// <param name="SelectedText">The text of a selected line.</param>
/// <param name="CurrentText">The text of the current line.</param>
/// <param name="Match">The matched text of a list line.</param>
/// <param name="SelectedMatch">The matched text of a selected line.</param>
/// <param name="CurrentMatch">The matched text of the current line.</param>
public readonly record struct FzfColourStripping(bool ListText, bool SelectedText, bool CurrentText, bool Match, bool SelectedMatch, bool CurrentMatch);
