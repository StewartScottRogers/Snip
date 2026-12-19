using System.Text;

namespace Snip.Fzf.Session.Editing;

/// <summary>The word motions and word kills of fzf's query editing.</summary>
public sealed partial class FzfQueryEditor
{
    private static readonly Func<Rune, Rune, bool> AlphanumericStart = FzfWordBoundary.AlphanumericStart;
    private static readonly Func<Rune, Rune, bool> AlphanumericEnd = FzfWordBoundary.AlphanumericEnd;
    private static readonly Func<Rune, Rune, bool> SubwordStart = FzfWordBoundary.SubwordStart;
    private static readonly Func<Rune, Rune, bool> SubwordEnd = FzfWordBoundary.SubwordEnd;
    private static readonly Func<Rune, Rune, bool> UnixWordStart = FzfWordBoundary.UnixWordStart;

    /// <summary>fzf's <c>backward-word</c>: to the start of the word before the cursor, or the start of the query.</summary>
    public void BackwardWord() => Cursor = PreviousStart(wordStart);

    /// <summary>fzf's <c>forward-word</c>: past the end of the word after the cursor, or to the end of the query.</summary>
    public void ForwardWord() => Cursor = NextEnd(wordEnd);

    /// <summary>fzf's <c>backward-subword</c>: <c>backward-word</c> that also stops where a lower-case letter meets an upper-case one.</summary>
    public void BackwardSubword() => Cursor = PreviousStart(SubwordStart);

    /// <summary>fzf's <c>forward-subword</c>: <c>forward-word</c> that also stops where a lower-case letter meets an upper-case one.</summary>
    public void ForwardSubword() => Cursor = NextEnd(SubwordEnd);

    /// <summary>fzf's <c>backward-kill-word</c>: kills back to where <see cref="BackwardWord"/> would move.</summary>
    /// <returns>True when the query was empty, so fzf fires <c>backward-eof</c>.</returns>
    public bool BackwardKillWord() => KillBackTo(wordStart);

    /// <summary>fzf's <c>backward-kill-subword</c>: kills back to where <see cref="BackwardSubword"/> would move.</summary>
    /// <returns>True when the query was empty, so fzf fires <c>backward-eof</c>.</returns>
    public bool BackwardKillSubword() => KillBackTo(SubwordStart);

    /// <summary>
    /// fzf's <c>unix-word-rubout</c>: kills back to the start of the run of non-white-space before the cursor (only
    /// ASCII white space separates, as Go's <c>\s</c>), taking the white space after it too.
    /// </summary>
    /// <returns>True when the query was empty, so fzf fires <c>backward-eof</c>.</returns>
    public bool UnixWordRubout() => KillBackTo(UnixWordStart);

    /// <summary>fzf's <c>kill-word</c>: kills forward to where <see cref="ForwardWord"/> would move.</summary>
    public void KillWord() => KillForwardTo(NextEnd(wordEnd));

    /// <summary>fzf's <c>kill-subword</c>: kills forward to where <see cref="ForwardSubword"/> would move.</summary>
    public void KillSubword() => KillForwardTo(NextEnd(SubwordEnd));

    private int PreviousStart(Func<Rune, Rune, bool> boundary) => FzfWordBoundary.FindLast(runes, Cursor, boundary) + 1;

    private int NextEnd(Func<Rune, Rune, bool> boundary) => Cursor + FzfWordBoundary.FindFirst(runes, Cursor, boundary) + 1;

    private bool KillBackTo(Func<Rune, Rune, bool> boundary)
    {
        bool wasEmpty = IsEmpty;
        if (Cursor > 0)
        {
            int start = PreviousStart(boundary);
            Kill(start, Cursor);
            Cursor = start;
        }

        return wasEmpty;
    }

    private void KillForwardTo(int end)
    {
        if (end > Cursor)
        {
            Kill(Cursor, end);
        }
    }
}
