using System.Text;

namespace Snip.Diff.Comparison;

/// <summary>
/// Turns a line into what is compared when some differences are ignored: two lines are equal when their keys are. The newline is
/// white space, so <c>-w</c>, <c>-b</c> and <c>-Z</c> also ignore that a last line has none.
/// </summary>
/// <param name="ignore">What is ignored.</param>
/// <param name="utf8">Whether the locale is a UTF-8 one, where characters past ASCII have a case and may be white space.</param>
/// <param name="tabSize">The columns between tab stops, which <c>-E</c> takes a tab to.</param>
public sealed class LineKey(LineIgnore ignore, bool utf8, int tabSize = 8)
{
    private const string AsciiSpace = " \t\n\v\f\r";
    private const int WidestWrittenTab = 64;
    private const string NotBreaking = "\u0085\u00a0\u2007\u202f";

    /// <summary>Gives a line's key.</summary>
    /// <param name="line">The line, its newline included.</param>
    /// <returns>The key; the line itself when nothing is ignored.</returns>
    public ReadOnlyMemory<byte> Of(ReadOnlyMemory<byte> line)
    {
        if (ignore == LineIgnore.None)
        {
            return line;
        }

        // Latin-1 keeps every byte as one character; UTF-8 text is read as characters.
        Encoding encoding = utf8 ? Encoding.UTF8 : Encoding.Latin1;
        string text = WithNewline(encoding.GetString(line.Span));
        text = WithoutSpace(text);
        if (ExpandsTabs)
        {
            text = ExpandTabs(text);
        }

        if (ignore.HasFlag(LineIgnore.Case))
        {
            text = Lower(text);
        }

        return encoding.GetBytes(text);
    }

    /// <summary>
    /// Tells whether two lines are the same for the files' common beginning and end, which nothing that is ignored makes longer:
    /// their bytes are the same, or differ only by a last line's missing newline where that is one with it.
    /// </summary>
    /// <param name="old">A line of the first file.</param>
    /// <param name="new">A line of the second file.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    internal bool SameAtAnEnd(ReadOnlySpan<byte> old, ReadOnlySpan<byte> @new) => ignore.HasFlag(LineIgnore.MissingNewline)
        ? old.TrimEnd((byte)'\n').SequenceEqual(@new.TrimEnd((byte)'\n'))
        : old.SequenceEqual(@new);

    // -w and -b take a tab as the white space it is, whatever columns it spans.
    private bool ExpandsTabs =>
        ignore.HasFlag(LineIgnore.TabExpansion) && (ignore & (LineIgnore.AllSpace | LineIgnore.SpaceChange)) == LineIgnore.None;

    private string WithNewline(string text) =>
        ignore.HasFlag(LineIgnore.MissingNewline) && !text.EndsWith('\n') ? text + "\n" : text;

    private string WithoutSpace(string text)
    {
        if (ignore.HasFlag(LineIgnore.AllSpace))
        {
            return new string([.. text.Where(character => !IsSpace(character))]);
        }

        if (ignore.HasFlag(LineIgnore.SpaceChange))
        {
            return Collapse(text);
        }

        return ignore.HasFlag(LineIgnore.TrailingSpace) ? text[..LengthBeforeSpace(text)] : text;
    }

    // Each run of white space becomes one space, and a run at the end goes.
    private string Collapse(string text)
    {
        StringBuilder collapsed = new(text.Length);
        int length = LengthBeforeSpace(text);
        bool spaced = false;
        for (int index = 0; index < length; index++)
        {
            bool space = IsSpace(text[index]);
            if (!space || !spaced)
            {
                collapsed.Append(space ? ' ' : text[index]);
            }

            spaced = space;
        }

        return collapsed.ToString();
    }

    private int LengthBeforeSpace(string text)
    {
        int length = text.Length;
        while (length > 0 && IsSpace(text[length - 1]))
        {
            length--;
        }

        return length;
    }

    // C's isspace; in a UTF-8 locale the other separators too.
    private bool IsSpace(char character) =>
        char.IsAscii(character) ? AsciiSpace.Contains(character) : utf8 && IsWideSpace(character);

    // The spaces that do not break are not white space to C.
    private static bool IsWideSpace(char character) => char.IsWhiteSpace(character) && !NotBreaking.Contains(character);

    private string Lower(string text) =>
        new([.. text.Select(character => utf8 || char.IsAscii(character) ? char.ToLowerInvariant(character) : character)]);

    // A tab goes to the next tab stop; a CR starts the columns again and a backspace goes back one.
    private string ExpandTabs(string text)
    {
        StringBuilder expanded = new(text.Length);
        long column = 0;
        long spaces = 0;
        foreach (char character in text)
        {
            if (character is ' ' or '\t')
            {
                long width = character == ' ' ? 1 : tabSize - (column % tabSize);
                spaces += width;
                column += width;
                continue;
            }

            AppendSpaces(expanded, spaces);
            spaces = 0;
            AppendCharacter(expanded, character);
            column = ColumnAfter(character, column);
        }

        AppendSpaces(expanded, spaces);
        return expanded.ToString();
    }

    // A tab can be very wide, so with wide tab stops a run of spaces is kept as its length, between two NULs.
    private void AppendSpaces(StringBuilder expanded, long spaces)
    {
        if (tabSize <= WidestWrittenTab)
        {
            expanded.Append(' ', (int)spaces);
        }
        else if (spaces > 0)
        {
            expanded.Append('\0').Append(spaces).Append('\0');
        }
    }

    // A NUL of the line itself is then written twice, so that it is not taken for a length.
    private void AppendCharacter(StringBuilder expanded, char character) =>
        expanded.Append(character, character == '\0' && tabSize > WidestWrittenTab ? 2 : 1);

    private static long ColumnAfter(char character, long column) => character switch
    {
        '\r' => 0,
        '\b' => Math.Max(column - 1, 0),

        // The second half of a surrogate pair takes no column of its own.
        _ => char.IsLowSurrogate(character) ? column : column + 1,
    };
}
