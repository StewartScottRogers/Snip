using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Screen;

/// <summary>
/// Select Graphic Rendition (<c>ESC[...m</c>): applies SGR parameters to a <see cref="CellStyle"/>, and
/// splits text carrying SGR codes into <see cref="StyledRun"/>s, as fzf's <c>--ansi</c> items and preview
/// text need. Understood: 0 reset; 1 bold, 2 dim, 3 italic, 4 underline, 5 and 6 blink, 7 reverse,
/// 9 strikethrough; 22 to 29 their off codes; 30-37, 90-97 and 38;5;n or 38;2;r;g;b foreground, 39 the
/// default; the 4x and 10x forms for the background. Other codes are ignored; a malformed 38 or 48 ends
/// the parameters, as xterm does.
/// </summary>
public static class SgrParser
{
    private static readonly Dictionary<int, (CellAttributes Set, CellAttributes Clear)> AttributeCodes = new()
    {
        [1] = (CellAttributes.Bold, CellAttributes.None),
        [2] = (CellAttributes.Dim, CellAttributes.None),
        [3] = (CellAttributes.Italic, CellAttributes.None),
        [4] = (CellAttributes.Underline, CellAttributes.None),
        [5] = (CellAttributes.Blink, CellAttributes.None),
        [6] = (CellAttributes.Blink, CellAttributes.None),
        [7] = (CellAttributes.Reverse, CellAttributes.None),
        [9] = (CellAttributes.Strikethrough, CellAttributes.None),
        [22] = (CellAttributes.None, CellAttributes.Bold | CellAttributes.Dim),
        [23] = (CellAttributes.None, CellAttributes.Italic),
        [24] = (CellAttributes.None, CellAttributes.Underline),
        [25] = (CellAttributes.None, CellAttributes.Blink),
        [27] = (CellAttributes.None, CellAttributes.Reverse),
        [29] = (CellAttributes.None, CellAttributes.Strikethrough),
    };

    private static readonly Dictionary<int, ColourCode> ColourCodes = CreateColourCodes();

    /// <summary>Splits text carrying SGR codes into runs, starting from the default style.</summary>
    /// <param name="text">The text; escape sequences other than SGR are removed, C0 controls are kept.</param>
    /// <returns>The non-empty runs in order, a new run wherever the style changes.</returns>
    public static IReadOnlyList<StyledRun> Parse(string text) => Parse(text, CellStyle.Default);

    /// <summary>Splits text carrying SGR codes into runs, starting from <paramref name="initialStyle"/>.</summary>
    /// <param name="text">The text; escape sequences other than SGR are removed, C0 controls are kept.</param>
    /// <param name="initialStyle">The style in effect before the text, such as the previous line's last.</param>
    /// <returns>The non-empty runs in order, a new run wherever the style changes.</returns>
    public static IReadOnlyList<StyledRun> Parse(string text, CellStyle initialStyle)
    {
        ArgumentNullException.ThrowIfNull(text);
        SgrRunCollector collector = new(initialStyle);
        new AnsiSequenceDecoder(collector).Decode(Encoding.UTF8.GetBytes(text));
        return collector.Finish();
    }

    /// <summary>Applies the parameters of one SGR sequence to a style; no parameters is a reset.</summary>
    /// <param name="style">The style before the sequence.</param>
    /// <param name="parameters">The sequence's parameters, an omitted one as 0.</param>
    /// <returns>The style after it.</returns>
    public static CellStyle Apply(CellStyle style, IReadOnlyList<int> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.Count == 0)
        {
            return CellStyle.Default;
        }

        int index = 0;
        while (index < parameters.Count)
        {
            index += ApplyCode(ref style, parameters, index);
        }

        return style;
    }

    private static int ApplyCode(ref CellStyle style, IReadOnlyList<int> parameters, int index)
    {
        int code = parameters[index];
        if (code == 0)
        {
            style = CellStyle.Default;
        }
        else if (AttributeCodes.TryGetValue(code, out (CellAttributes Set, CellAttributes Clear) change))
        {
            style = style with { Attributes = (style.Attributes & ~change.Clear) | change.Set };
        }
        else
        {
            return ApplyColourCode(ref style, parameters, index);
        }

        return 1;
    }

    private static int ApplyColourCode(ref CellStyle style, IReadOnlyList<int> parameters, int index)
    {
        if (!ColourCodes.TryGetValue(parameters[index], out ColourCode code))
        {
            return 1;
        }

        (int consumed, TerminalColour? colour) = code.Colour is TerminalColour fixedColour
            ? (1, fixedColour)
            : ReadExtendedColour(parameters, index);
        if (colour is TerminalColour found)
        {
            style = WithColour(style, code.Foreground, found);
        }

        return consumed;
    }

    private static (int Consumed, TerminalColour? Colour) ReadExtendedColour(IReadOnlyList<int> parameters, int index)
    {
        int remaining = parameters.Count - index;
        int mode = remaining > 1 ? parameters[index + 1] : 0;
        return mode switch
        {
            5 => ReadIndexedColour(parameters, index, remaining),
            2 => ReadRgbColour(parameters, index, remaining),
            _ => (remaining, null),
        };
    }

    private static (int Consumed, TerminalColour? Colour) ReadIndexedColour(IReadOnlyList<int> parameters, int index, int remaining) =>
        remaining > 2 && parameters[index + 2] <= byte.MaxValue
            ? (3, TerminalColour.FromAnsi((byte)parameters[index + 2]))
            : (remaining, null);

    private static (int Consumed, TerminalColour? Colour) ReadRgbColour(IReadOnlyList<int> parameters, int index, int remaining) =>
        remaining > 4 && parameters.Skip(index + 2).Take(3).All(part => part <= byte.MaxValue)
            ? (5, TerminalColour.FromRgb((byte)parameters[index + 2], (byte)parameters[index + 3], (byte)parameters[index + 4]))
            : (remaining, null);

    private static Dictionary<int, ColourCode> CreateColourCodes()
    {
        Dictionary<int, ColourCode> codes = new()
        {
            [38] = new ColourCode(Foreground: true, Colour: null),
            [39] = new ColourCode(Foreground: true, TerminalColour.Default),
            [48] = new ColourCode(Foreground: false, Colour: null),
            [49] = new ColourCode(Foreground: false, TerminalColour.Default),
        };
        for (byte index = 0; index < 8; index++)
        {
            codes[30 + index] = new ColourCode(Foreground: true, TerminalColour.FromAnsi(index));
            codes[40 + index] = new ColourCode(Foreground: false, TerminalColour.FromAnsi(index));
            codes[90 + index] = new ColourCode(Foreground: true, TerminalColour.FromAnsi((byte)(index + 8)));
            codes[100 + index] = new ColourCode(Foreground: false, TerminalColour.FromAnsi((byte)(index + 8)));
        }

        return codes;
    }
    private static CellStyle WithColour(CellStyle style, bool foreground, TerminalColour colour) =>
        foreground ? style with { Foreground = colour } : style with { Background = colour };

    /// <summary>A colour SGR code: which colour it sets, and to what; no colour means 38 or 48, read from the parameters after it.</summary>
    private readonly record struct ColourCode(bool Foreground, TerminalColour? Colour);
}
