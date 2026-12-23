using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// Applies the parameters of one SGR sequence to a <see cref="FzfPreviewAnsiState"/> as fzf 0.76.0's <c>interpretCode</c>
/// does, which differs from a terminal and from <c>SgrParser</c>: 6 is not blinking, colons and semicolons part parameters
/// alike, an omitted parameter is skipped, a colour cut short is unset, and a component past 255 is not refused.
/// </summary>
/// <param name="start">The state before the sequence.</param>
internal sealed class FzfPreviewSgr(FzfPreviewAnsiState start)
{
    private const int ForegroundSlot = 0;
    private const int BackgroundSlot = 1;
    private const int UnderlineSlot = 2;

    private static readonly Dictionary<long, (CellAttributes Set, CellAttributes Clear)> AttributeCodes = new()
    {
        [1] = (CellAttributes.Bold, CellAttributes.None),
        [2] = (CellAttributes.Dim, CellAttributes.None),
        [3] = (CellAttributes.Italic, CellAttributes.None),
        [4] = (CellAttributes.Underline, CellAttributes.None),
        [5] = (CellAttributes.Blink, CellAttributes.None),
        [7] = (CellAttributes.Reverse, CellAttributes.None),
        [9] = (CellAttributes.Strikethrough, CellAttributes.None),
        [22] = (CellAttributes.None, CellAttributes.Bold | CellAttributes.Dim),
        [23] = (CellAttributes.None, CellAttributes.Italic),
        [24] = (CellAttributes.None, CellAttributes.Underline),
        [25] = (CellAttributes.None, CellAttributes.Blink),
        [27] = (CellAttributes.None, CellAttributes.Reverse),
        [29] = (CellAttributes.None, CellAttributes.Strikethrough),
    };

    private static readonly Dictionary<long, int> ExtendedColourCodes = new() { [38] = ForegroundSlot, [48] = BackgroundSlot, [58] = UnderlineSlot };

    private static readonly Dictionary<long, (int Slot, long Colour)> ColourCodes = CreateColourCodes();

    // Foreground, background and underline colour; the last is read only to know which parameters belong to it.
    private readonly long[] colours = [start.Foreground, start.Background, FzfPreviewAnsiState.Unset];
    private CellAttributes attributes = start.Attributes;
    private int slot;
    private ColourPart expected = ColourPart.None;

    /// <summary>What the next parameter is.</summary>
    private enum ColourPart
    {
        None,
        Kind,
        Index,
        Red,
        Green,
        Blue,
    }

    /// <summary>The state after the sequence.</summary>
    /// <param name="parameters">The text between <c>ESC[</c> and <c>m</c>.</param>
    public FzfPreviewAnsiState Apply(string parameters)
    {
        bool hasParameter = false;
        ReadOnlySpan<char> remaining = parameters;
        while (remaining.Length > 0)
        {
            long number = Next(ref remaining, out char separator);
            if (number >= 0)
            {
                hasParameter = true;
                Take(number, separator, ref remaining);
            }
        }

        if (!hasParameter)
        {
            Reset();
        }

        if (expected != ColourPart.None)
        {
            colours[slot] = FzfPreviewAnsiState.Unset;
        }

        return start with { Foreground = colours[ForegroundSlot], Background = colours[BackgroundSlot], Attributes = attributes };
    }

    /// <summary><c>parseAnsiCode</c>: takes the first parameter (-1 when it is not a number) and the separator after it off <paramref name="parameters"/>.</summary>
    private static long Next(ref ReadOnlySpan<char> parameters, out char separator)
    {
        int end = parameters.IndexOfAny(';', ':');
        if (end < 0)
        {
            separator = '\0';
            long last = NumberOf(parameters);
            parameters = [];
            return last;
        }

        separator = parameters[end];
        long number = NumberOf(parameters[..end]);
        parameters = parameters[(end + 1)..];
        return number;
    }

    private static long NumberOf(ReadOnlySpan<char> digits)
    {
        if (digits.Length == 0 || digits.Contains('?'))
        {
            return -1;
        }

        long number = 0;
        foreach (char digit in digits)
        {
            number = unchecked((number * 10) + digit - '0');
        }

        return number;
    }

    /// <summary>Takes one parameter as a code or as part of a colour.</summary>
    private void Take(long number, char separator, ref ReadOnlySpan<char> rest)
    {
        switch (expected)
        {
            case ColourPart.None:
                TakeCode(number, separator, ref rest);
                break;
            case ColourPart.Kind:
                expected = number switch { 2 => ColourPart.Red, 5 => ColourPart.Index, _ => ColourPart.None };
                break;
            case ColourPart.Index:
                colours[slot] = number;
                expected = ColourPart.None;
                break;
            case ColourPart.Red:
                colours[slot] = FzfPreviewAnsiState.RgbFlag | (number << 16);
                expected = ColourPart.Green;
                break;
            case ColourPart.Green:
                colours[slot] |= number << 8;
                expected = ColourPart.Blue;
                break;
            default:
                colours[slot] |= number;
                expected = ColourPart.None;
                break;
        }
    }

    private void TakeCode(long code, char separator, ref ReadOnlySpan<char> rest)
    {
        if (code == 0)
        {
            Reset();
        }
        else if (code == 4 && separator == ':')
        {
            long style = Next(ref rest, out _);
            attributes = style == 0 ? attributes & ~CellAttributes.Underline : attributes | CellAttributes.Underline;
        }
        else if (AttributeCodes.TryGetValue(code, out (CellAttributes Set, CellAttributes Clear) change))
        {
            attributes = (attributes & ~change.Clear) | change.Set;
        }
        else
        {
            TakeColourCode(code);
        }
    }

    private void TakeColourCode(long code)
    {
        if (ExtendedColourCodes.TryGetValue(code, out int extendedSlot))
        {
            slot = extendedSlot;
            expected = ColourPart.Kind;
        }
        else if (ColourCodes.TryGetValue(code, out (int Slot, long Colour) change))
        {
            colours[change.Slot] = change.Colour;
        }
    }

    private static Dictionary<long, (int Slot, long Colour)> CreateColourCodes()
    {
        Dictionary<long, (int Slot, long Colour)> codes = new()
        {
            [39] = (ForegroundSlot, FzfPreviewAnsiState.Unset),
            [49] = (BackgroundSlot, FzfPreviewAnsiState.Unset),
            [59] = (UnderlineSlot, FzfPreviewAnsiState.Unset),
        };
        for (int index = 0; index < 8; index++)
        {
            codes[30 + index] = (ForegroundSlot, index);
            codes[40 + index] = (BackgroundSlot, index);
            codes[90 + index] = (ForegroundSlot, index + 8);
            codes[100 + index] = (BackgroundSlot, index + 8);
        }

        return codes;
    }

    private void Reset()
    {
        Array.Fill(colours, FzfPreviewAnsiState.Unset, 0, UnderlineSlot);
        attributes = CellAttributes.None;
    }
}
