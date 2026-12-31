using System.Text;

namespace Snip.Diff;

/// <summary>What of the output a colour is for.</summary>
internal enum DiffColour
{
    /// <summary>Not coloured.</summary>
    None,

    /// <summary>A file's header, <c>hd</c>.</summary>
    Header,

    /// <summary>Line numbers, <c>ln</c>.</summary>
    Line,

    /// <summary>Added lines, <c>ad</c>.</summary>
    Added,

    /// <summary>Deleted lines, <c>de</c>.</summary>
    Deleted,
}

/// <summary>
/// The colours of <c>--palette</c>, written as <c>LS_COLORS</c> is: <c>name=value</c> between colons, where a value may hold the
/// escapes <c>\e</c>, <c>\033</c>, <c>\x1b</c> and <c>^[</c>.
/// </summary>
internal sealed class DiffPalette
{
    private const string Unparsable = "diff: unparsable value for --palette\n";
    private const string NamedControls = "abefnrtv";
    private const string ControlValues = "\a\b\e\f\n\r\t\v";

    private readonly Dictionary<string, byte[]> codes = new(StringComparer.Ordinal)
    {
        ["lc"] = "\e["u8.ToArray(),
        ["rc"] = "m"u8.ToArray(),
        ["ec"] = [],
        ["rs"] = "0"u8.ToArray(),
        ["hd"] = "1"u8.ToArray(),
        ["ad"] = "32"u8.ToArray(),
        ["de"] = "31"u8.ToArray(),
        ["ln"] = "36"u8.ToArray(),
    };

    /// <summary>Reads a palette. What was read before a fault stays.</summary>
    /// <param name="text">The palette, or <see langword="null"/> for the colours diff has.</param>
    /// <returns>The palette, and what diff says of it when it cannot read it all.</returns>
    public static (DiffPalette Palette, string? Complaint) Read(string? text)
    {
        DiffPalette palette = new();
        return (palette, palette.Take(Encoding.UTF8.GetBytes(text ?? string.Empty)));
    }

    /// <summary>The bytes that start a colour.</summary>
    /// <param name="colour">The colour, not <see cref="DiffColour.None"/>.</param>
    /// <returns>The bytes.</returns>
    public byte[] Start(DiffColour colour) => Sequence(colour switch
    {
        DiffColour.Header => "hd",
        DiffColour.Line => "ln",
        DiffColour.Added => "ad",
        _ => "de",
    });

    /// <summary>The bytes that end any colour.</summary>
    /// <returns>The bytes.</returns>
    public byte[] End() => Sequence("rs");

    private byte[] Sequence(string name) => [.. codes["lc"], .. codes[name], .. codes["rc"]];

    private string? Take(ReadOnlySpan<byte> text)
    {
        int at = 0;
        while (at < text.Length)
        {
            if (text[at] == ':')
            {
                at++;
            }
            else if (TakeEntry(text, ref at) is { } complaint)
            {
                return complaint;
            }
        }

        return null;
    }

    private string? TakeEntry(ReadOnlySpan<byte> text, ref int at)
    {
        if (at + 2 >= text.Length || text[at + 2] != '=')
        {
            return Unparsable;
        }

        string name = Encoding.UTF8.GetString(text.Slice(at, 2));
        at += 3;
        List<byte> value = [];
        if (!codes.ContainsKey(name) || !TakeValue(text, ref at, value))
        {
            return $"diff: unrecognized prefix: {name}\n{Unparsable}";
        }

        codes[name] = [.. value];
        return null;
    }

    private static bool TakeValue(ReadOnlySpan<byte> text, ref int at, List<byte> value)
    {
        while (at < text.Length && text[at] != ':')
        {
            byte next = text[at++];
            int read = next switch
            {
                (byte)'\\' => Escape(text, ref at),
                (byte)'^' => Caret(text, ref at),
                _ => next,
            };
            if (read < 0)
            {
                return false;
            }

            value.Add((byte)read);
        }

        return true;
    }

    // ^@ to ^~ are control characters; -1 for anything else. ^? is DEL, and as in the pinned diff the ? is then read again.
    private static int Caret(ReadOnlySpan<byte> text, ref int at)
    {
        int next = at < text.Length ? text[at] : -1;
        if (next == '?')
        {
            return 127;
        }

        at++;
        return next is >= '@' and <= '~' ? next & 0x1F : -1;
    }

    private static int Escape(ReadOnlySpan<byte> text, ref int at)
    {
        if (at >= text.Length)
        {
            return -1;
        }

        byte next = text[at++];
        return next switch
        {
            >= (byte)'0' and <= (byte)'7' => Digits(text, ref at, next - '0', 8),
            (byte)'x' or (byte)'X' => Digits(text, ref at, 0, 16),
            _ => Named(next),
        };
    }

    private static int Named(byte letter)
    {
        int named = NamedControls.IndexOf((char)letter, StringComparison.Ordinal);
        if (named >= 0)
        {
            return ControlValues[named];
        }

        return letter switch
        {
            (byte)'?' => 127,
            (byte)'_' => ' ',
            _ => letter,
        };
    }

    // Every digit of the base that follows; the low byte is kept.
    private static int Digits(ReadOnlySpan<byte> text, ref int at, int value, int radix)
    {
        while (at < text.Length && DigitValue((char)text[at]) is int digit && digit < radix)
        {
            value = ((value * radix) + digit) & 0xFF;
            at++;
        }

        return value;
    }

    private static int DigitValue(char character) => char.IsAsciiHexDigit(character) ? Convert.ToInt32(character.ToString(), 16) : 16;
}
