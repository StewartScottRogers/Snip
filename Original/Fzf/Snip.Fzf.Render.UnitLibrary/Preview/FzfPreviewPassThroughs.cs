using System.Text;
using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The sequences of preview text that fzf 0.76.0 sends to the terminal untouched instead of drawing them (<c>findPassThrough</c>,
/// <c>isSafePassThrough</c>, <c>wrapPassThrough</c> and <c>isImagePassThrough</c> in <c>src/terminal.go</c>, MIT): Kitty and
/// Sixel graphics, iTerm2 commands, and any of them wrapped for tmux.
/// </summary>
internal static class FzfPreviewPassThroughs
{
    private const string TmuxStart = "\u001bPtmux;";
    private const string StringTerminator = "\u001b\\";
    private const string KittyStart = "\u001b_G";
    private const string Iterm2Start = "\u001b]1337;";
    private const int PixelsInBand = 6;

    private static readonly Regex Start = new(@"\x1bPtmux;\x1b\x1b|\x1b(?:_G|P[0-9;]*q)|\x1b\]1337;", RegexOptions.CultureInvariant);
    private static readonly Regex TmuxEnd = new(@"[^\x1b]\x1b\\", RegexOptions.CultureInvariant);
    private static readonly Regex GraphicsEnd = new(@"\x1b\\\r?", RegexOptions.CultureInvariant);
    private static readonly Regex Iterm2End = new(@"\x07|\x1b\\", RegexOptions.CultureInvariant);
    private static readonly Regex SixelStart = new(@"^\x1bP[0-9;]*q", RegexOptions.CultureInvariant);

    /// <summary>A graphics sequence with nothing but printable ASCII in it, the only kind fzf passes on.</summary>
    private static readonly Regex Safe = new(@"^\x1b(?:(?:_G|P[0-9;]*q)[\x20-\x7e]*\x1b\\|\]1337;[\x20-\x7e]*(?:\x07|\x1b\\))\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// <c>extractPassThroughs</c>: <paramref name="line"/> without its pass-through sequences, and those of them fzf passes
    /// on. One that never ends is left in the line, with everything after it.
    /// </summary>
    public static (string Text, IReadOnlyList<string> PassThroughs) Extract(string line)
    {
        StringBuilder text = new();
        List<string> passThroughs = [];
        int index = 0;
        while (Next(line, index) is (int start, int end))
        {
            text.Append(line, index, start - index);
            string passThrough = line[start..end];
            if (IsSafe(passThrough))
            {
                passThroughs.Add(passThrough);
            }

            index = end;
        }

        return (text.Append(line, index, line.Length - index).ToString(), passThroughs);
    }

    /// <summary>
    /// The rows of the preview fzf takes a sequence it passes on to need. A Sixel image needs those its bands of six
    /// pixels cover, as many as it has <c>-</c>, where the terminal reports its height in pixels; an iTerm2 command, and a
    /// Sixel image where the terminal does not, need <paramref name="height"/>. Any other sequence needs none.
    /// </summary>
    /// <param name="passThrough">The sequence.</param>
    /// <param name="height">The preview's rows.</param>
    /// <param name="terminal">The whole terminal's size.</param>
    public static double RowsTaken(string passThrough, int height, TerminalSize terminal)
    {
        // The tmux wrapper doubles the ESC that starts the inner sequence.
        string inner = passThrough.StartsWith(TmuxStart + "\u001b", StringComparison.Ordinal) ? passThrough[(TmuxStart.Length + 1)..] : passThrough;
        bool isSixel = SixelStart.IsMatch(inner);
        if (isSixel && terminal.PixelHeight > 0)
        {
            // In floating point, as fzf divides: bands times 6 times rows may be more than an integer holds.
            return Math.Ceiling((double)passThrough.AsSpan().Count('-') * PixelsInBand * terminal.Rows / terminal.PixelHeight);
        }

        return isSixel || inner.StartsWith(Iterm2Start, StringComparison.Ordinal) ? height : 0;
    }

    /// <summary>
    /// A Kitty sequence in tmux's pass-through wrapper, its carriage return kept outside; anything else as it is. tmux takes
    /// a bare one for the pane's title.
    /// </summary>
    public static string WrappedForTmux(string passThrough)
    {
        if (!passThrough.StartsWith(KittyStart, StringComparison.Ordinal))
        {
            return passThrough;
        }

        string sequence = passThrough.TrimEnd('\r');
        string doubled = sequence.Replace("\u001b", "\u001b\u001b", StringComparison.Ordinal);
        return TmuxStart + doubled + StringTerminator + passThrough[sequence.Length..];
    }

    /// <summary>
    /// <c>containsImage</c>: whether a line has a sequence that draws an image, safe or not. Kitty commands that only
    /// transmit or delete do not.
    /// </summary>
    public static bool ContainsImage(string line)
    {
        int index = 0;
        while (Next(line, index) is (int start, int end))
        {
            if (IsImage(line[start..end]))
            {
                return true;
            }

            index = end;
        }

        return false;
    }

    private static bool IsImage(string passThrough)
    {
        string sequence = passThrough.StartsWith(TmuxStart, StringComparison.Ordinal)
            ? passThrough[TmuxStart.Length..].Replace("\u001b\u001b", "\u001b", StringComparison.Ordinal)
            : passThrough;
        if (sequence.StartsWith(KittyStart, StringComparison.Ordinal))
        {
            return DisplaysImage(sequence[KittyStart.Length..]);
        }

        if (sequence.StartsWith(Iterm2Start, StringComparison.Ordinal))
        {
            string command = sequence[Iterm2Start.Length..];
            return command.StartsWith("File=", StringComparison.Ordinal) || command.StartsWith("MultipartFile=", StringComparison.Ordinal);
        }

        return SixelStart.IsMatch(sequence);
    }

    /// <summary>Whether a Kitty command transmits and displays, or puts an image already transmitted.</summary>
    private static bool DisplaysImage(string command)
    {
        // The control data ends at the payload's delimiter or at the terminator, which every command has.
        return command[..command.AsSpan().IndexOfAny(';', '\u001b')].Split(',').Any(key => key is "a=T" or "a=p");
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
