using System.Text;

namespace Snip.Fzf.Render.List;

/// <summary>
/// fzf 0.76.0's <c>Terminal.trimLeft</c> (<c>src/terminal.go</c>, MIT): drops graphemes from the left until the rest fits
/// in the width less the ellipsis. Graphemes are dropped a tab stop's worth at a time, and a tab counts as a whole tab
/// stop with the graphemes before it in its batch as nothing, so the text after a tab keeps its place.
/// </summary>
internal sealed class FzfLeftTrim
{
    private readonly List<(int Runes, int Width)> waiting = [];
    private readonly int limit;
    private int widthLeft;
    private int trimmed;

    private FzfLeftTrim(int limit) => this.limit = limit;

    /// <summary>Trims <paramref name="runes"/> from the left to fit in <paramref name="width"/> columns less <paramref name="ellipsisWidth"/>.</summary>
    /// <param name="runes">The text.</param>
    /// <param name="width">The columns.</param>
    /// <param name="ellipsisWidth">The columns the ellipsis takes.</param>
    /// <param name="tabstop">The columns between tab stops.</param>
    /// <returns>The runes left, and how many were dropped.</returns>
    public static (Rune[] Runes, int Trimmed) Trim(Rune[] runes, int width, int ellipsisWidth, int tabstop)
    {
        FzfLeftTrim trim = new(Math.Max(0, width) - ellipsisWidth);
        List<(int Runes, int Width)> batch = [];
        int runningWidth = 0;
        int batchWidth = 0;
        foreach ((string text, int count) in FzfRowText.GraphemesOf(runes))
        {
            int graphemeWidth = FzfRowText.WidthAt(text, runningWidth, tabstop);
            runningWidth += graphemeWidth;
            trim.widthLeft += graphemeWidth;
            batch.Add((count, graphemeWidth));
            batchWidth += graphemeWidth;
            if (batchWidth >= tabstop || text == "\t")
            {
                batchWidth = 0;
                trim.Queue(batch, text == "\t", tabstop);
                batch.Clear();
                trim.DropWhileTooWide();
            }
        }

        trim.Queue(batch, false, tabstop);
        trim.DropWhileTooWide();
        return (runes[trim.trimmed..], trim.trimmed);
    }

    private void Queue(List<(int Runes, int Width)> batch, bool endsInTab, int tabstop)
    {
        if (endsInTab)
        {
            batch = [.. batch[..^1].Select(item => (item.Runes, 0)), (batch[^1].Runes, tabstop)];
        }

        waiting.AddRange(batch);
    }

    private void DropWhileTooWide()
    {
        int dropped = 0;
        while (dropped < waiting.Count && widthLeft > limit)
        {
            widthLeft -= waiting[dropped].Width;
            trimmed += waiting[dropped].Runes;
            dropped++;
        }

        waiting.RemoveRange(0, dropped);
    }
}
