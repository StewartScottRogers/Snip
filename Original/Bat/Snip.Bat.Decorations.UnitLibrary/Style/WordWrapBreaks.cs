using System.Globalization;

namespace Snip.Bat.Decorations.Style;

/// <summary>
/// Finds where <c>--wrap=word</c> starts a new line, bat 0.27.0's <c>word_wrap_breaks</c> (src/printer.rs): at the
/// last whitespace that fits, or inside a word longer than a line. The whole line is searched at once, because the
/// whitespace to break at can be in an earlier highlighted stretch.
/// </summary>
/// <param name="width">The columns left for text beside the panel.</param>
internal sealed class WordWrapBreaks(int width)
{
    private readonly HashSet<int> breaks = [];
    private int index;
    private int lineWidth;
    private int? lastWhitespace;
    private int widthAfterWhitespace;
    private int graphemesAfterWhitespace;
    private bool skippingWhitespace;

    /// <summary>
    /// Finds the breaks of one line.
    /// </summary>
    /// <param name="texts">The line's stretches of text, without its terminator.</param>
    /// <param name="width">The columns left for text beside the panel.</param>
    /// <returns>The indices, counted in characters as a reader sees them (grapheme clusters) over the whole line, that start a new line.</returns>
    public static IReadOnlySet<int> Find(IEnumerable<string> texts, int width)
    {
        WordWrapBreaks finder = new(width);
        foreach (string grapheme in texts.SelectMany(Graphemes))
        {
            finder.Add(grapheme);
            finder.index++;
        }

        return finder.breaks;
    }

    /// <summary>
    /// Splits text into grapheme clusters.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The clusters, in order.</returns>
    public static IEnumerable<string> Graphemes(string text)
    {
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            yield return elements.GetTextElement();
        }
    }

    private void Add(string grapheme)
    {
        bool whitespace = char.IsWhiteSpace(grapheme[0]);
        if (skippingWhitespace && whitespace)
        {
            return;
        }

        skippingWhitespace = false;
        int graphemeWidth = DisplayWidth.OfGrapheme(grapheme);
        lineWidth += graphemeWidth;
        CountSinceWhitespace(whitespace, graphemeWidth);
        if (lineWidth > width)
        {
            Break(graphemeWidth);
        }
    }

    private void CountSinceWhitespace(bool whitespace, int graphemeWidth)
    {
        if (whitespace)
        {
            lastWhitespace = index;
            widthAfterWhitespace = 0;
            graphemesAfterWhitespace = 0;
            return;
        }

        widthAfterWhitespace += graphemeWidth;
        graphemesAfterWhitespace++;
    }

    private void Break(int graphemeWidth)
    {
        if (lastWhitespace is int whitespace)
        {
            breaks.Add(whitespace);
            lastWhitespace = null;
            lineWidth = widthAfterWhitespace;
            skippingWhitespace = graphemesAfterWhitespace == 0;
        }

        if (lineWidth > width)
        {
            breaks.Add(index);
            lineWidth = graphemeWidth;
        }
    }
}
