namespace Snip.Fzf.Render.Sections;

/// <summary>The spinner at one moment.</summary>
/// <param name="Frame">The frame shown, or null when it is not spinning.</param>
/// <param name="Width">The columns a frame takes, 0 without a spinner.</param>
internal readonly record struct FzfInfoSpinner(string? Frame, int Width)
{
    /// <summary>The columns of the spinner and the margin after it, 0 without a spinner (<c>spinnerLen</c>).</summary>
    public int WidthWithMargin => Width == 0 ? 0 : Width + 1;

    /// <summary>What is drawn in the spinner's columns: the frame, or blanks.</summary>
    public string Text => Frame ?? new string(' ', Width);

    /// <summary>Whether a frame that takes columns is shown.</summary>
    public bool IsSpinning => Frame is not null && Width > 0;
}
