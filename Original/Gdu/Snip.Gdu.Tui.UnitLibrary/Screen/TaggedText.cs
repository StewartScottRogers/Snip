using System.Text.RegularExpressions;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Screen;

/// <summary>
/// Text in which a tview style tag, <c>[text colour:background:attributes:link]</c>, changes how what follows is drawn. gdu puts
/// the config file's colours into such tags as they are, so one that makes no valid tag is shown as text (ADR-0320).
/// </summary>
internal sealed class TaggedText
{
    // A config file can hold a colour of any length, and no terminal shows more than this of it.
    private const int LongestTagged = 10_000;

    private const string Colour = "-|#[0-9A-Fa-f]{6}|[A-Za-z][A-Za-z0-9]*";

    // A style tag, or a region tag, which changes nothing here.
    private static readonly Regex Tag = new(
        $"""\G\[(?:(?!\])(?<text>{Colour})?(?::(?<background>{Colour})?(?::(?<attributes>-|[buildsrBUILDSR]+)?(?::(?:-|[^\]-][^\]]*)?)?)?)?|"[A-Za-z0-9_,;: .-]*")\]""",
        RegexOptions.CultureInvariant);

    // What tview's Escape makes of a text that looks like a tag; its last bracket but one is not shown.
    private static readonly Regex EscapedTag = new(@"\G\[[^\[\]]+\[+\]", RegexOptions.CultureInvariant);

    private readonly CellStyle initial;
    private CellStyle style;

    /// <summary>Initializes a new instance of the <see cref="TaggedText"/> class.</summary>
    /// <param name="initial">The style at the start, which a <c>-</c> in a tag goes back to.</param>
    public TaggedText(CellStyle initial)
    {
        this.initial = initial;
        style = initial;
    }

    /// <summary>Gets the text so far.</summary>
    public StyledText Text { get; } = new();

    /// <summary>Adds text as it is, whatever it looks like.</summary>
    /// <param name="text">The text.</param>
    /// <returns>This text, to add more.</returns>
    public TaggedText Append(string text)
    {
        Text.Append(text, style);
        return this;
    }

    /// <summary>Adds text whose tags change the style. Of the attributes only bold is drawn, and a link is not made.</summary>
    /// <param name="tagged">The text, of which only the first 10,000 characters count.</param>
    /// <returns>This text, to add more.</returns>
    public TaggedText AppendTagged(string tagged)
    {
        string read = tagged[..Math.Min(tagged.Length, LongestTagged)];
        int position = 0;
        while (position < read.Length)
        {
            Match tag = Tag.Match(read, position);
            if (tag.Success)
            {
                Text.Tag(tag.Length);
                Apply(tag.Groups);
                position += tag.Length;
            }
            else
            {
                position += AppendUpToNextBracket(read, position);
            }
        }

        return this;
    }

    /// <summary>Adds a size or count of the footer in the colours of its number and of its text.</summary>
    /// <param name="theme">The colours.</param>
    /// <param name="number">The number, with its unit if it has one.</param>
    /// <returns>This text, to add more.</returns>
    public TaggedText AppendFooterNumber(TuiTheme theme, string number)
    {
        (string digits, string unit) = SizeParts.Split(number);
        return AppendTagged(theme.FooterNumberTag).Append(digits).AppendTagged(theme.FooterTextTag).Append(unit);
    }

    // Gives how much of the tagged text that was.
    private int AppendUpToNextBracket(string tagged, int start)
    {
        Match escaped = EscapedTag.Match(tagged, start);
        int next = tagged.IndexOf('[', start + 1);
        int length = escaped.Success ? escaped.Length : (next < 0 ? tagged.Length : next) - start;
        Append(escaped.Success ? escaped.Value.Remove(length - 2, 1) : tagged.Substring(start, length));
        return length;
    }

    private void Apply(GroupCollection tag)
    {
        style = new CellStyle(
            ColourOf(tag["text"], style.Foreground, initial.Foreground),
            ColourOf(tag["background"], style.Background, initial.Background),
            tag["attributes"].Value.Aggregate(style.IsBold, (isBold, attribute) => attribute switch
            {
                'b' => true,
                'B' => false,
                '-' => initial.IsBold,
                _ => isBold,
            }));
    }

    private static TerminalColour ColourOf(Group named, TerminalColour current, TerminalColour first) => named.Value switch
    {
        "" => current,
        "-" => first,
        _ => NamedColour.Find(named.Value),
    };
}
