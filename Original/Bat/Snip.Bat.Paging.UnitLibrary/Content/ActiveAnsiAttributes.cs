using System.Globalization;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// The text attributes an input's own escape sequences have switched on so far, as bat 0.27.0's <c>AnsiStyle</c>
/// (src/vscreen.rs) keeps them: SGR colours and styles, the G0/G1 character set and the OSC 8 hyperlink. bat's
/// decorated output writes them again before each stretch of text.
/// </summary>
public sealed class ActiveAnsiAttributes
{
    private const string Csi = "\u001B[";
    private const string Osc = "\u001B]";
    private const string EndHyperlink = "\u001B]8;;\u001B\\";

    private static readonly Dictionary<ushort, Attribute> SwitchedOn = new()
    {
        [1] = Attribute.Bold,
        [2] = Attribute.Dim,
        [3] = Attribute.Italic,
        [4] = Attribute.Underline,
        [7] = Attribute.Reverse,
        [9] = Attribute.Strike,
    };

    private static readonly Dictionary<ushort, Attribute[]> SwitchedOff = new()
    {
        [0] =
        [
            Attribute.Foreground, Attribute.Background, Attribute.UnderlineColour, Attribute.Bold, Attribute.Dim,
            Attribute.Underline, Attribute.Italic, Attribute.Strike, Attribute.Reverse,
        ],
        [22] = [Attribute.Bold, Attribute.Dim],
        [23] = [Attribute.Italic],
        [24] = [Attribute.Underline],
        [27] = [Attribute.Reverse],
        [29] = [Attribute.Strike],
    };

    private static readonly (ushort First, ushort Last, Attribute Attribute)[] ColourCodes =
    [
        (30, 39, Attribute.Foreground),
        (40, 49, Attribute.Background),
        (58, 59, Attribute.UnderlineColour),
        (90, 97, Attribute.Foreground),
        (100, 107, Attribute.Background),
    ];

    private readonly SortedDictionary<Attribute, string> active = [];

    // In the order bat writes them.
    private enum Attribute
    {
        Foreground,
        Background,
        UnderlineColour,
        Charset,
        Bold,
        Dim,
        Underline,
        Italic,
        Strike,
        Reverse,
        Hyperlink,
    }

    /// <summary>Gets the sequence that ends the active hyperlink, or nothing without one. bat ends no other attribute.</summary>
    public string HyperlinkEnd => active.ContainsKey(Attribute.Hyperlink) ? EndHyperlink : string.Empty;

    /// <summary>
    /// Applies one escape sequence. A sequence that sets no attribute bat tracks changes nothing.
    /// </summary>
    /// <param name="sequence">The whole sequence, as <see cref="EscapeSequenceScanner"/> splits it from the line.</param>
    public void Update(string sequence)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        string sevenBit = SevenBit(sequence);
        if (sevenBit.StartsWith(Csi, StringComparison.Ordinal))
        {
            ApplyCsi(sevenBit[Csi.Length..]);
        }
        else if (sevenBit.StartsWith(Osc, StringComparison.Ordinal))
        {
            ApplyOsc(sevenBit[Osc.Length..], sequence);
        }
        else if (sevenBit.StartsWith("\u001B(", StringComparison.Ordinal) || sevenBit.StartsWith("\u001B)", StringComparison.Ordinal))
        {
            // bat keeps one character after the parenthesis, even when it is not the final one.
            active[Attribute.Charset] = string.Concat(sequence.EnumerateRunes().Take(3));
        }
    }

    /// <summary>Gets the sequences that switch the active attributes on, in bat's order.</summary>
    /// <returns>The sequences, or nothing when no attribute is active.</returns>
    public override string ToString() => string.Concat(active.Values);

    private static string SevenBit(string sequence) => sequence switch
    {
        ['\u009B', .. string body] => Csi + body,
        ['\u009D', .. string body] => Osc + body,
        _ => sequence,
    };

    private void ApplyCsi(string body)
    {
        if (body.EndsWith('m'))
        {
            string parameters = string.Concat(body.TakeWhile(character => char.IsBetween(character, '\u0030', '\u003F')));
            ApplySgr(new Queue<ushort>(parameters.Split(';').Select(ParseCode)));
        }
    }

    // An empty, malformed or too large parameter counts as 0, a reset.
    private static ushort ParseCode(string parameter) =>
        ushort.TryParse(parameter, NumberStyles.None, CultureInfo.InvariantCulture, out ushort code) ? code : (ushort)0;

    private void ApplySgr(Queue<ushort> codes)
    {
        while (codes.TryDequeue(out ushort code))
        {
            if (ColouredBy(code) is Attribute coloured)
            {
                active[coloured] = ColourSequence(code, codes);
            }
            else if (SwitchedOn.TryGetValue(code, out Attribute attribute))
            {
                active[attribute] = Sgr(code);
            }
            else
            {
                SwitchOff(code);
            }
        }
    }

    private void SwitchOff(ushort code)
    {
        foreach (Attribute attribute in SwitchedOff.GetValueOrDefault(code, []))
        {
            active.Remove(attribute);
        }
    }

    private static Attribute? ColouredBy(ushort code)
    {
        foreach ((ushort first, ushort last, Attribute attribute) in ColourCodes)
        {
            if (code >= first && code <= last)
            {
                return attribute;
            }
        }

        return null;
    }

    private static string ColourSequence(ushort code, Queue<ushort> following) => (code % 10) switch
    {
        8 => ExtendedColourSequence(code, following),
        9 => string.Empty,
        _ => Sgr(code),
    };

    // bat writes a palette or RGB colour cut short with the numbers it has.
    private static string ExtendedColourSequence(ushort code, Queue<ushort> following)
    {
        if (!following.TryDequeue(out ushort format))
        {
            return string.Empty;
        }

        int count = format switch
        {
            5 => 1,
            2 => 3,
            _ => 0,
        };
        return count == 0 ? Sgr(code, format) : Sgr(code, format, JoinNext(following, count));
    }

    private static string JoinNext(Queue<ushort> codes, int count)
    {
        List<ushort> taken = [];
        while (taken.Count < count && codes.TryDequeue(out ushort code))
        {
            taken.Add(code);
        }

        return string.Join(';', taken);
    }

    private static string Sgr(params object[] parameters) => $"{Csi}{string.Join(';', parameters)}m";

    private void ApplyOsc(string body, string sequence)
    {
        string command = body.Split('\u0007', '\u001B', '\u009C')[0];
        if (command.StartsWith("8;", StringComparison.Ordinal))
        {
            ApplyHyperlink(command.Split(';', 3), sequence);
        }
    }

    // OSC 8 ; parameters ; address: without an address it ends the hyperlink.
    private void ApplyHyperlink(string[] fields, string sequence)
    {
        if (fields is [_, _, not ""])
        {
            active[Attribute.Hyperlink] = sequence;
        }
        else
        {
            active.Remove(Attribute.Hyperlink);
        }
    }
}
