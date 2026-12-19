using System.Text;

namespace Snip.Fzf.Session.Editing;

/// <summary>
/// The finder's query: its text, the cursor and the kill buffer, with every edit fzf's query-editing actions make
/// (fzf 0.76.0, <c>src/terminal.go</c>). The text is a list of runes, as fzf's <c>[]rune</c> input is, so the cursor
/// counts runes: a combining mark or a wide character is one position, and <c>backward-char</c> steps between a letter
/// and its combining mark. This class only edits; the actions that call it, and what fzf does when an edit reports an
/// empty query (quit, or the <c>backward-eof</c> event), belong to the keymap.
/// </summary>
public sealed partial class FzfQueryEditor
{
    private readonly List<Rune> runes;
    private readonly Func<Rune, Rune, bool> wordStart;
    private readonly Func<Rune, Rune, bool> wordEnd;
    private List<Rune> killed = [];

    /// <summary>An empty query whose words are runs of letters and numbers.</summary>
    public FzfQueryEditor()
        : this(string.Empty, wordSeparator: null)
    {
    }

    /// <summary>
    /// <paramref name="query"/> (fzf's <c>--query</c>) with the cursor at its end; with <paramref name="filepathWord"/>
    /// (fzf's <c>--filepath-word</c>) words are the segments between this platform's path separators, as fzf uses
    /// <c>os.PathSeparator</c>.
    /// </summary>
    /// <param name="query">The query to start from.</param>
    /// <param name="filepathWord">Whether <c>--filepath-word</c> is on.</param>
    public FzfQueryEditor(string query, bool filepathWord)
        : this(query, filepathWord ? Path.DirectorySeparatorChar : null)
    {
    }

    /// <summary>
    /// <paramref name="query"/> with the cursor at its end; words are the segments between
    /// <paramref name="wordSeparator"/>s (fzf's <c>--filepath-word</c> with that separator), or runs of letters and
    /// numbers when it is null.
    /// </summary>
    /// <param name="query">The query to start from.</param>
    /// <param name="wordSeparator">The path separator <c>--filepath-word</c> uses, or null when it is off.</param>
    public FzfQueryEditor(string query, char? wordSeparator)
    {
        ArgumentNullException.ThrowIfNull(query);
        runes = [.. query.EnumerateRunes()];
        Cursor = runes.Count;
        wordStart = wordSeparator is char startSeparator
            ? FzfWordBoundary.PathSegmentStart(new Rune(startSeparator))
            : AlphanumericStart;
        wordEnd = wordSeparator is char endSeparator
            ? FzfWordBoundary.PathSegmentEnd(new Rune(endSeparator))
            : AlphanumericEnd;
    }

    /// <summary>The query text.</summary>
    public string Text => Join(runes);

    /// <summary>The query's length in runes.</summary>
    public int Length => runes.Count;

    /// <summary>Whether the query is empty.</summary>
    public bool IsEmpty => runes.Count == 0;

    /// <summary>The cursor: how many runes of the query come before it, from 0 to <see cref="Length"/>.</summary>
    public int Cursor { get; private set; }

    /// <summary>The query's text before the cursor.</summary>
    public string TextBeforeCursor => Join(runes.Take(Cursor));

    /// <summary>The query's text from the cursor on.</summary>
    public string TextAfterCursor => Join(runes.Skip(Cursor));

    /// <summary>The kill buffer: what the last kill removed, which <see cref="Yank"/> puts back. fzf keeps one, not a ring.</summary>
    public string KillBuffer => Join(killed);

    /// <summary>How many edits have changed the text; an edit that leaves the text as it was does not count.</summary>
    public int ChangeCount { get; private set; }

    /// <summary>
    /// The cursor's column within the query, in terminal cells: the width of <see cref="TextBeforeCursor"/>, as fzf
    /// places its cursor (measured: <c>日本語</c> then Left puts the cursor four cells after the prompt).
    /// </summary>
    /// <param name="columnsOf">The renderer's display width of a text (fzf's grapheme widths and tab stops).</param>
    /// <returns>The cells the text before the cursor takes.</returns>
    public int CursorColumn(Func<string, int> columnsOf)
    {
        ArgumentNullException.ThrowIfNull(columnsOf);
        return columnsOf(TextBeforeCursor);
    }

    /// <summary>A typed character (fzf's <c>char</c> event): inserts it at the cursor and moves past it.</summary>
    /// <param name="character">The character typed.</param>
    public void Insert(Rune character) => Put(character.ToString());

    /// <summary>fzf's <c>put(...)</c> and pasted text: inserts <paramref name="text"/> at the cursor and moves past it.</summary>
    /// <param name="text">The text to insert.</param>
    public void Put(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<Rune> inserted = [.. text.EnumerateRunes()];
        Splice(Cursor, 0, inserted);
        Cursor += inserted.Count;
    }

    /// <summary>fzf's <c>change-query(...)</c>: replaces the query and puts the cursor at its end.</summary>
    /// <param name="query">The new query.</param>
    public void ChangeQuery(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        Splice(0, runes.Count, [.. query.EnumerateRunes()]);
        Cursor = runes.Count;
    }

    /// <summary>fzf's <c>clear-query</c>: empties the query, leaving the kill buffer as it is.</summary>
    public void ClearQuery() => ChangeQuery(string.Empty);

    /// <summary>
    /// fzf's <c>cancel</c>: with a query, empties it into the kill buffer; without one fzf quits instead.
    /// </summary>
    /// <returns>True when the query was empty, so fzf quits.</returns>
    public bool Cancel()
    {
        if (IsEmpty)
        {
            return true;
        }

        killed = [.. runes];
        ClearQuery();
        return false;
    }

    /// <summary>Moves the cursor to <paramref name="position"/> runes, kept within the query (a mouse click).</summary>
    /// <param name="position">The rune position wanted.</param>
    public void MoveCursorTo(int position) => Cursor = Math.Clamp(position, 0, runes.Count);

    /// <summary>fzf's <c>backward-char</c>: one rune left.</summary>
    public void BackwardChar() => MoveCursorTo(Cursor - 1);

    /// <summary>fzf's <c>forward-char</c>: one rune right.</summary>
    public void ForwardChar() => MoveCursorTo(Cursor + 1);

    /// <summary>fzf's <c>beginning-of-line</c>.</summary>
    public void BeginningOfLine() => Cursor = 0;

    /// <summary>fzf's <c>end-of-line</c>.</summary>
    public void EndOfLine() => Cursor = runes.Count;

    /// <summary>fzf's <c>backward-delete-char</c>: deletes the rune before the cursor.</summary>
    /// <returns>True when the query was empty, so fzf fires <c>backward-eof</c>.</returns>
    public bool BackwardDeleteChar()
    {
        bool wasEmpty = IsEmpty;
        if (Cursor > 0)
        {
            Splice(Cursor - 1, 1, []);
            Cursor--;
        }

        return wasEmpty;
    }

    /// <summary>fzf's <c>backward-delete-char/eof</c>: <c>backward-delete-char</c>, except fzf quits on an empty query.</summary>
    /// <returns>True when the query was empty, so fzf quits.</returns>
    public bool BackwardDeleteCharEof() => BackwardDeleteChar();

    /// <summary>fzf's <c>delete-char</c>: deletes the rune at the cursor.</summary>
    /// <returns>True when a rune was deleted.</returns>
    public bool DeleteChar()
    {
        if (Cursor >= runes.Count)
        {
            return false;
        }

        Splice(Cursor, 1, []);
        return true;
    }

    /// <summary>fzf's <c>delete-char/eof</c>: <c>delete-char</c>, except fzf quits on an empty query.</summary>
    /// <returns>True when the query was empty, so fzf quits.</returns>
    public bool DeleteCharEof() => !DeleteChar() && Cursor == 0;

    /// <summary>fzf's <c>kill-line</c>: kills from the cursor to the end.</summary>
    public void KillLine()
    {
        if (Cursor < runes.Count)
        {
            Kill(Cursor, runes.Count);
        }
    }

    /// <summary>fzf's <c>unix-line-discard</c>: kills from the start to the cursor.</summary>
    /// <returns>True when the query was empty, so fzf fires <c>backward-eof</c>.</returns>
    public bool UnixLineDiscard()
    {
        bool wasEmpty = IsEmpty;
        if (Cursor > 0)
        {
            Kill(0, Cursor);
            Cursor = 0;
        }

        return wasEmpty;
    }

    /// <summary>fzf's <c>yank</c>: inserts the kill buffer at the cursor and moves past it.</summary>
    public void Yank() => Put(KillBuffer);

    private void Kill(int start, int end)
    {
        killed = runes.GetRange(start, end - start);
        Splice(start, end - start, []);
    }

    private void Splice(int start, int removedCount, List<Rune> inserted)
    {
        if (runes.GetRange(start, removedCount).SequenceEqual(inserted))
        {
            return;
        }

        runes.RemoveRange(start, removedCount);
        runes.InsertRange(start, inserted);
        ChangeCount++;
    }

    private static string Join(IEnumerable<Rune> text) => string.Concat(text.Select(rune => rune.ToString()));
}
