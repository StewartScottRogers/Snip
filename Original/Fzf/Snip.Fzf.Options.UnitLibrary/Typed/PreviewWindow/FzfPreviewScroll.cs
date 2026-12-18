namespace Snip.Fzf.Options.Typed.PreviewWindow;

/// <summary>
/// A <c>--preview-window</c> scroll offset, <c>+SCROLL[OFFSETS][/DENOM]</c>: the line the preview starts at, from a
/// field of the current line plus fixed offsets, less a fraction of the preview's height.
/// </summary>
/// <param name="Expression">The token as given, such as <c>+{2}+3/3</c>; fzf replaces its placeholder for each line.</param>
/// <param name="Field">
/// The placeholder's field, the text between <c>+{</c> and <c>}</c> (<c>2</c>, <c>-1</c> or <c>n</c>), or
/// <see langword="null"/> when the expression has none.
/// </param>
/// <param name="Offsets">The fixed offsets in order, <c>+3-1</c> giving 3 and -1; one too large for Go's <c>int</c> is 0, as fzf reads it.</param>
/// <param name="Denominator">
/// The <c>/DENOM</c> (or <c>-/DENOM</c>, which fzf reads the same): the start moves up by the preview's height over
/// it, so the line lands that far down; 0 when there is none.
/// </param>
public sealed record FzfPreviewScroll(string Expression, string? Field, IReadOnlyList<long> Offsets, long Denominator);
