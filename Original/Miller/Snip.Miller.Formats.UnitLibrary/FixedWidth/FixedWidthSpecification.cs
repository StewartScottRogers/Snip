using System.Globalization;
using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.FixedWidth;

/// <summary>Reads a <c>--fixed</c> specification, as Miller's <c>NewFixedWidthSplitter</c> does, into the byte offsets that part a line's columns.</summary>
internal static class FixedWidthSpecification
{
    private const string WidthsPrefix = "widths:";

    /// <summary>Finds the offsets at which one column ends and the next starts.</summary>
    /// <param name="specification">The specification.</param>
    /// <param name="referenceRow">The UTF-8 text of the block's first line, which the alignment forms measure.</param>
    /// <returns>The offsets, ascending; none when the whole line is one column.</returns>
    /// <exception cref="MillerFormatException">The specification is not one Miller knows, or a width in it is not a positive number.</exception>
    public static List<long> FindBoundaries(string specification, ReadOnlySpan<byte> referenceRow)
    {
        if (specification.StartsWith(WidthsPrefix, StringComparison.Ordinal))
        {
            return FromWidths(specification[WidthsPrefix.Length..]);
        }

        return specification switch
        {
            "left-align" => FromLeftAligned(referenceRow, multiWord: false),
            "left-align-multi-word" => FromLeftAligned(referenceRow, multiWord: true),
            "right-align" => FromRightAligned(referenceRow, multiWord: false),
            "right-align-multi-word" => FromRightAligned(referenceRow, multiWord: true),
            _ => throw new MillerFormatException($"mlr: unknown spec: {specification}"),
        };
    }

    private static List<long> FromWidths(string widths)
    {
        List<long> boundaries = [];
        long position = 0;
        foreach (string text in widths.Length == 0 ? [] : widths.Split(','))
        {
            position += ParseWidth(text);
            boundaries.Add(position);
        }

        return boundaries;
    }

    private static long ParseWidth(string text)
    {
        string number = text.Trim();
        if (!IsSignedDigits(number))
        {
            throw InvalidWidth(text, number, "invalid syntax");
        }

        if (!long.TryParse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long width))
        {
            throw InvalidWidth(text, number, "value out of range");
        }

        return width > 0 ? width : throw new MillerFormatException($"mlr: not a positive width: {text}");
    }

    private static bool IsSignedDigits(string number)
    {
        string digits = number.StartsWith('-') || number.StartsWith('+') ? number[1..] : number;
        return digits.Length > 0 && digits.All(char.IsAsciiDigit);
    }

    /// <summary>Makes the error for a width Go's <c>strconv.Atoi</c> refuses, which names it as given and then quoted.</summary>
    private static MillerFormatException InvalidWidth(string text, string number, string reason) =>
        new($"mlr: invalid width: {text}, error: strconv.Atoi: parsing {GoQuotedText.Quote(number)}: {reason}");

    /// <summary>A column starts at a word after a space; with multi-word names, only where the spaces before the word include an even one, counting every space from the start of the row, as Miller does not start the count again at a word.</summary>
    private static List<long> FromLeftAligned(ReadOnlySpan<byte> row, bool multiWord)
    {
        List<long> boundaries = [];
        bool inColumn = true;
        bool oneSpaceSeen = false;
        for (int index = 0; index < row.Length; index++)
        {
            if (row[index] != ' ')
            {
                if (!inColumn)
                {
                    boundaries.Add(index);
                }

                inColumn = true;
            }
            else if (multiWord && !oneSpaceSeen)
            {
                oneSpaceSeen = true;
            }
            else
            {
                inColumn = false;
                oneSpaceSeen = false;
            }
        }

        return boundaries;
    }

    /// <summary>A column ends at the space after a word; with multi-word names, only where a second space follows that one.</summary>
    private static List<long> FromRightAligned(ReadOnlySpan<byte> row, bool multiWord)
    {
        List<long> boundaries = [];
        int wordEnd = -1;
        bool inWord = false;
        for (int index = 0; index < row.Length; index++)
        {
            if (row[index] != ' ')
            {
                inWord = true;
                wordEnd = -1;
                continue;
            }

            wordEnd = inWord ? index : wordEnd;
            if (wordEnd >= 0 && inWord != multiWord)
            {
                boundaries.Add(wordEnd);
                wordEnd = -1;
            }

            inWord = false;
        }

        return boundaries;
    }
}
