using System.Globalization;
using System.Text;
using Snip.Fzf.Query;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// The word at a clicked header or footer column, translated from fzf 0.76.0's <c>addClickHeaderWord</c> and
/// <c>addClickFooterWord</c> (<c>src/terminal.go</c>, MIT).
/// </summary>
public static class FzfClickedWords
{
    /// <summary>Finds the header word at a click.</summary>
    /// <param name="header">The header.</param>
    /// <param name="line">The clicked line, from 1 (<see cref="FzfSectionClicks.HeaderLine"/>).</param>
    /// <param name="column">The clicked column, from 1.</param>
    /// <returns>The word, or <see langword="null"/> when the click hit none.</returns>
    public static FzfClickedHeaderWord? InHeader(FzfHeaderText header, int line, int column)
    {
        ArgumentNullException.ThrowIfNull(header);
        IReadOnlyList<string> lines = header.LinesFromTop;
        if (!IsLine(lines, line) || lines[line - 1].Length == 0)
        {
            return null;
        }

        string text = WithoutColours(lines[line - 1]);
        IReadOnlyList<FzfFieldToken> words = FzfFieldTokenizer.Tokenize(text, header.Delimiter);
        int wordsAbove = lines.Take(line - 1).Sum(above => FzfFieldTokenizer.Tokenize(WithoutColours(above), header.Delimiter).Count);
        int? openEnded = line == lines.Count ? words.Count - 1 : null;
        return HeaderWordAt(text, words, header.Tabstop, column - 1) is (int index, string word)
            ? new FzfClickedHeaderWord(word, Nth(wordsAbove + index + 1, isOpenEnded: index == openEnded))
            : null;
    }

    /// <summary>Finds the footer word at a click; footer words are always separated by blanks, whatever <c>--delimiter</c> says.</summary>
    /// <param name="footer">The footer's lines; colour codes are allowed.</param>
    /// <param name="tabstop">The columns of a tab stop (<c>--tabstop</c>).</param>
    /// <param name="line">The clicked line, from 1 (<see cref="FzfSectionClicks.FooterLine"/>).</param>
    /// <param name="column">The clicked column, from 1.</param>
    /// <returns>The word (<c>FZF_CLICK_FOOTER_WORD</c>), or <see langword="null"/> when the click hit none.</returns>
    public static string? InFooter(IReadOnlyList<string> footer, int tabstop, int line, int column)
    {
        ArgumentNullException.ThrowIfNull(footer);
        if (!IsLine(footer, line))
        {
            return null;
        }

        string text = FzfTabbedText.Expand(WithoutColours(footer[line - 1]), 0, tabstop);
        return FzfFieldTokenizer.Tokenize(text, FzfFieldDelimiter.Awk)
            .Where(token => IsHit(token.Text.TrimEnd(), token.PrefixLength, tabstop, column - 1))
            .Select(token => token.Text.TrimEnd())
            .FirstOrDefault();
    }

    private static string Nth(int number, bool isOpenEnded) => number.ToString(CultureInfo.InvariantCulture) + (isOpenEnded ? ".." : string.Empty);

    private static bool IsLine(IReadOnlyList<string> lines, int line) => line >= 1 && line <= lines.Count;

    private static string WithoutColours(string text) => string.Concat(SgrParser.Parse(text).Select(run => run.Text));

    private static (int Index, string Word)? HeaderWordAt(string text, IReadOnlyList<FzfFieldToken> words, int tabstop, int column)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        int start = 0;
        int previousPrefix = 0;
        for (int index = 0; index < words.Count; index++)
        {
            // fzf counts a word's prefix in runes but cuts the line there in bytes, so words after a character of more
            // than one byte are found left of where they are drawn (measured: --header 'あい foo bar').
            start += FzfTabbedText.Width(RunesOf(bytes.AsSpan(previousPrefix..words[index].PrefixLength)), start, tabstop);
            previousPrefix = words[index].PrefixLength;
            string word = FzfTabbedText.Expand(words[index].Text, start, tabstop).TrimEnd();
            if (IsHit(word, start, tabstop, column))
            {
                return (index, word);
            }
        }

        return null;
    }

    // The column is compared with the word's leading blanks as if the word began the line, as fzf does.
    private static bool IsHit(string word, int start, int tabstop, int column)
    {
        int leadingBlanks = Encoding.UTF8.GetByteCount(word.AsSpan(0, word.Length - word.TrimStart().Length));
        return column >= leadingBlanks && column >= start && column < start + FzfTabbedText.Width(word, start, tabstop);
    }

    // The bytes as Go converts them to runes: each byte that is not part of a whole character is one U+FFFD.
    private static string RunesOf(ReadOnlySpan<byte> bytes)
    {
        StringBuilder text = new();
        while (!bytes.IsEmpty)
        {
            bool isWhole = Rune.DecodeFromUtf8(bytes, out Rune rune, out int length) == System.Buffers.OperationStatus.Done;
            text.Append(rune.ToString());
            bytes = bytes[(isWhole ? length : 1)..];
        }

        return text.ToString();
    }
}
