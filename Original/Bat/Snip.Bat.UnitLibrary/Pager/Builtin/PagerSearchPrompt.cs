using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.Pager.Builtin;

/// <summary>What a key did to the search prompt.</summary>
internal enum PagerSearchStatus
{
    /// <summary>The prompt stays open.</summary>
    Typing,

    /// <summary>Enter: search for what is typed.</summary>
    Confirmed,

    /// <summary>Esc.</summary>
    Cancelled,
}

/// <summary>The line a search is typed at after <c>/</c> or <c>?</c>, with minus's editing keys.</summary>
internal sealed class PagerSearchPrompt
{
    // minus's WORD, the range from ) to + included.
    private static readonly Regex Word = new("""([\w_]+)|([-?~@#!$%^&*()-+={}\[\]:;\\|'/?<>.,"]+)|\W""", RegexOptions.CultureInvariant);

    private readonly List<Rune> term = [];

    /// <summary>Gets the term typed.</summary>
    public string Term => string.Concat(term);

    /// <summary>Gets how many characters stand before the cursor.</summary>
    public int Cursor { get; private set; }

    /// <summary>Gets the columns the characters before the cursor take.</summary>
    public int CursorColumns => PagerText.Width(string.Concat(term.Take(Cursor)));

    /// <summary>Takes a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the prompt stays open.</returns>
    public PagerSearchStatus Press(PagerKey key)
    {
        if (key.Code is PagerKeyCode.Enter or PagerKeyCode.Escape)
        {
            return key.Code == PagerKeyCode.Enter ? PagerSearchStatus.Confirmed : PagerSearchStatus.Cancelled;
        }

        Edit(key);
        return PagerSearchStatus.Typing;
    }

    private void Edit(PagerKey key)
    {
        if (key.Code == PagerKeyCode.Character)
        {
            term.Insert(Cursor++, key.Character);
        }
        else if (key.Code == PagerKeyCode.Backspace && Cursor > 0)
        {
            term.RemoveAt(--Cursor);
        }
        else if (key.Code == PagerKeyCode.Delete && Cursor < term.Count)
        {
            term.RemoveAt(Cursor);
        }
        else
        {
            Cursor = Move(key.Code);
        }
    }

    private int Move(PagerKeyCode code) => code switch
    {
        PagerKeyCode.Left => Math.Max(Cursor - 1, 0),
        PagerKeyCode.Right => Math.Min(Cursor + 1, term.Count),
        PagerKeyCode.Home => 0,
        PagerKeyCode.End => term.Count,
        PagerKeyCode.ControlLeft => WordStarts().LastOrDefault(start => start < Cursor),
        PagerKeyCode.ControlRight => WordStarts().Where(start => start > Cursor).DefaultIfEmpty(term.Count).First(),
        _ => Cursor,
    };

    private IEnumerable<int> WordStarts()
    {
        string text = Term;
        return Word.Matches(text).Select(match => text[..match.Index].EnumerateRunes().Count());
    }
}
