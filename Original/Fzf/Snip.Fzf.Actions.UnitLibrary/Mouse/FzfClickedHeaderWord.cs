namespace Snip.Fzf.Actions.Mouse;

/// <summary>The header word that was clicked.</summary>
/// <param name="Word">The word (<c>FZF_CLICK_HEADER_WORD</c>).</param>
/// <param name="Nth">Its field number for <c>--nth</c>, such as <c>2</c>, or <c>3..</c> for the header's last word (<c>FZF_CLICK_HEADER_NTH</c>).</param>
public sealed record FzfClickedHeaderWord(string Word, string Nth);
