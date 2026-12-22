namespace Snip.Fzf.Actions.Mouse;

/// <summary>The moving part of a scroll bar, translated from fzf 0.76.0's <c>getScrollbar</c> (<c>src/terminal.go</c>, MIT).</summary>
/// <param name="Length">Its lines; 0 when everything fits and there is no scroll bar.</param>
/// <param name="Start">Its first line, from the start of the bar.</param>
internal readonly record struct FzfScrollbarThumb(int Length, int Start)
{
    /// <summary>The thumb for <paramref name="total"/> entries of <paramref name="linesEach"/> lines in <paramref name="height"/> lines, scrolled to <paramref name="offset"/>.</summary>
    public static FzfScrollbarThumb For(int linesEach, int total, int height, int offset)
    {
        if (total * linesEach <= height)
        {
            return default;
        }

        int length = Math.Max(1, height * height / (total * linesEach));
        int start = total == height ? 0 : Math.Min(height - length, ((height * linesEach) - length) * offset / ((total * linesEach) - height));
        return new FzfScrollbarThumb(length, start);
    }

    /// <summary>Where the thumb starts when its middle is dragged to <paramref name="line"/>, kept on a bar of <paramref name="height"/> lines.</summary>
    public int StartCentredOn(int line, int height) => Math.Max(Math.Min(line - (Length / 2), height - Length), 0);

    /// <summary>The scroll offset that puts the thumb at <paramref name="start"/>, for <paramref name="hidden"/> lines out of sight and <paramref name="travel"/> lines the thumb can move.</summary>
    public static int OffsetAt(int start, int hidden, int travel) => (int)Math.Ceiling((double)start * hidden / Math.Max(1, travel));
}
