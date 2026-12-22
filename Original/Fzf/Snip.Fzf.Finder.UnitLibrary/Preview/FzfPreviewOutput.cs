namespace Snip.Fzf.Finder.Preview;

/// <summary>What a preview command has printed at one moment, fzf 0.76.0's <c>previewResult</c>.</summary>
/// <param name="Version">Which command, or which screen of a command that clears it, the lines are from.</param>
/// <param name="Lines">The lines so far.</param>
/// <param name="Offset">The line to show first, or <see langword="null"/> to stay where the preview is scrolled to.</param>
/// <param name="Spinner">The spinner's character while the command runs, otherwise empty.</param>
internal sealed record FzfPreviewOutput(long Version, ArraySegment<string> Lines, int? Offset, string Spinner);
