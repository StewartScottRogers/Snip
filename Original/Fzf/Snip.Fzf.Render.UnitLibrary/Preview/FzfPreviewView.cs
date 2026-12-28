namespace Snip.Fzf.Render.Preview;

/// <summary>What the preview shows: a command's output so far and where it is scrolled to.</summary>
/// <param name="Lines">The output's lines as the command wrote them, escape sequences and line ends included.</param>
/// <param name="Offset">The line at the top, below any <c>~N</c> header, from zero; <see cref="FzfPreviewScrolling"/> gives it.</param>
public sealed record FzfPreviewView(IReadOnlyList<string> Lines, int Offset)
{
    /// <summary>The spinner's character while the command runs, otherwise empty.</summary>
    public string Spinner { get; init; } = string.Empty;

    /// <summary>
    /// Whether a new command has written nothing for a while, so fzf shows <c>Loading ..</c> over the lines it still has
    /// (<c>printPreviewDelayed</c>).
    /// </summary>
    public bool IsLoading { get; init; }

    /// <summary>
    /// Whether this redraws the same output at the same offset, as when only the spinner moved or the command ended. fzf then
    /// stops after the first line and takes output of several lines for scrollable, even when it all fits.
    /// </summary>
    public bool IsUnchanged { get; init; }

    /// <summary>
    /// Which drawing of the output this is. The frame writer sends the output's graphics to the terminal again when this
    /// changes, so it stays the same while nothing new is printed.
    /// </summary>
    public long Print { get; init; }
}
