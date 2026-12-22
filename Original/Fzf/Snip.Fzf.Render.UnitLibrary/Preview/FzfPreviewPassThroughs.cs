using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The sequences of preview text that fzf 0.76.0 sends to the terminal untouched instead of drawing them (<c>findPassThrough</c>
/// and <c>isSafePassThrough</c>): Kitty and Sixel graphics, iTerm2 commands, and either of them wrapped for tmux. A
/// <c>ScreenFrame</c> holds only text, so they are taken out of the line and not drawn.
/// </summary>
internal static class FzfPreviewPassThroughs
{
    private const string TmuxStart = "\u001bPtmux;";
    private const string StringTerminator = "\u001b\\";

    private static readonly Regex Start = new(@"\x1bPtmux;\x1b\x1b|\x1b(?:_G|P[0-9;]*q)|\x1b\]1337;", RegexOptions.CultureInvariant);
    private static readonly Regex TmuxEnd = new(@"[^\x1b]\x1b\\", RegexOptions.CultureInvariant);
    private static readonly Regex GraphicsEnd = new(@"\x1b\\\r?", RegexOptions.CultureInvariant);
    private static readonly Regex Iterm2End = new(@"\x07|\x1b\\", RegexOptions.CultureInvariant);

    /// <summary>A graphics sequence with nothing but printable ASCII in it, the only kind fzf passes on.</summary>
    private static readonly Regex Safe = new(@"^\x1b(?:(?:_G|P[0-9;]*q)[\x20-\x7e]*\x1b\\|\]1337;[\x20-\x7e]*(?:\x07|\x1b\\))$", RegexOptions.CultureInvariant);

    /// <summary>
    /// <c>extractPassThroughs</c>: <paramref name="line"/> without its pass-through sequences, and whether fzf would pass any
    /// on. One that never ends is left in the line, with everything after it.
    /// </summary>
    public static (string Text, bool HasPassThrough) Extract(string line)
    {
        StringBuilder text = new();
        bool hasPassThrough = false;
        int index = 0;
        while (Next(line, index) is (int start, int end))
        {
            text.Append(line, index, start - index);
            hasPassThrough |= IsSafe(line[start..end]);
            index = end;
        }

        return (text.Append(line, index, line.Length - index).ToString(), hasPassThrough);
    }

    private static (int Start, int End)? Next(string line, int index)
    {
        Match start = Start.Match(line, index);
        if (!start.Success)
        {
            return null;
        }

        Match end = EndOf(start.Value).Match(line, start.Index + start.Length);
        return end.Success ? (start.Index, end.Index + end.Length) : null;
    }

    private static Regex EndOf(string start)
    {
        if (start.StartsWith(TmuxStart, StringComparison.Ordinal))
        {
            return TmuxEnd;
        }

        return start.EndsWith("1337;", StringComparison.Ordinal) ? Iterm2End : GraphicsEnd;
    }

    private static bool IsSafe(string passThrough)
    {
        string sequence = passThrough.TrimEnd('\r');
        if (sequence.StartsWith(TmuxStart, StringComparison.Ordinal))
        {
            // tmux takes every ESC of the sequence it wraps doubled.
            string wrapped = sequence[TmuxStart.Length..^StringTerminator.Length];
            sequence = wrapped.Replace("\u001b\u001b", string.Empty, StringComparison.Ordinal).Contains('\u001b', StringComparison.Ordinal)
                ? string.Empty
                : wrapped.Replace("\u001b\u001b", "\u001b", StringComparison.Ordinal);
        }

        return Safe.IsMatch(sequence);
    }
}
