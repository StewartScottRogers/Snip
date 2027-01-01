using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Diff;

/// <summary>
/// Reads a group or line format as the pinned diff was measured to: a <c>%</c> that begins nothing known is written as it is, and
/// what follows it is read on. One parser reads one format.
/// </summary>
internal sealed class FormatParser
{
    /// <summary>The most columns the conversions of one format may pad to.</summary>
    public const int MostPadding = 1_000_000;

    /// <summary>The deepest conditions may stand in one another.</summary>
    public const int DeepestCondition = 100;

    private const string GroupLetters = "eflmnEFLMN";
    private const string LineLetters = "n";

    // Each is anchored where the reading has got to, and none backtracks over more than the digits it has just read. The flags
    // are atomic: 0 is a flag and a digit of the width, and trying every split of many zeros takes their number squared.
    private static readonly Regex CharacterDirective = new(@"\Gc'(?:\\(?<octal>[0-7]{1,3})|(?<plain>[\x00-\x7F-['\\]]))'");
    private static readonly Regex ConditionDirective = new(@"\G\((?<left>[0-9]+|[eflmnEFLMN])=(?<right>[0-9]+|[eflmnEFLMN])\?");
    private static readonly Regex NumberDirective =
        new(@"\G(?<flags>(?>[-'0]*))(?<width>[0-9]*)(?:\.(?<precision>[0-9]*))?(?<conversion>[doxX])(?<letter>[A-Za-z])");

    private readonly string format;
    private readonly bool group;
    private int at;
    private int depth;
    private long padding;

    private FormatParser(string format, bool group)
    {
        this.format = format;
        this.group = group;
    }

    /// <summary>Reads a group format.</summary>
    /// <param name="format">The format.</param>
    /// <returns>Its pieces.</returns>
    /// <exception cref="DiffTroubleException">It pads too much, or its conditions are too deep.</exception>
    public static IReadOnlyList<FormatPart> Group(string format) => new FormatParser(format, group: true).Read('\0', ends: false);

    /// <summary>Reads a line format.</summary>
    /// <param name="format">The format.</param>
    /// <returns>Its pieces.</returns>
    /// <exception cref="DiffTroubleException">It pads too much.</exception>
    public static IReadOnlyList<FormatPart> Line(string format) => new FormatParser(format, group: false).Read('\0', ends: false);

    // The pieces up to the end, or up to the terminator of a condition's branch.
    private List<FormatPart> Read(char terminator, bool ends)
    {
        List<FormatPart> parts = [];
        StringBuilder text = new();
        while (at < format.Length && !(ends && format[at] == terminator))
        {
            if (format[at] != '%')
            {
                text.Append(format[at++]);
            }
            else if (Directive() is { } part)
            {
                Keep(parts, text);
                parts.Add(part);
            }
            else
            {
                text.Append('%');
            }
        }

        Keep(parts, text);
        return parts;
    }

    private static void Keep(List<FormatPart> parts, StringBuilder text)
    {
        if (text.Length > 0)
        {
            parts.Add(new TextPart(Encoding.UTF8.GetBytes(text.ToString())));
            text.Clear();
        }
    }

    // What the % at the current place begins, having read it; or null, having read the % alone (or both of %%).
    private FormatPart? Directive()
    {
        at++;
        if (at < format.Length && format[at] == '%')
        {
            at++;
            return null;
        }

        return Character() ?? (group ? GroupDirective() : LineContents()) ?? Number();
    }

    private TextPart? Character()
    {
        Match match = CharacterDirective.Match(format, at);
        if (!match.Success)
        {
            return null;
        }

        at += match.Length;
        Group octal = match.Groups["octal"];
        return new TextPart([octal.Success ? (byte)Convert.ToInt32(octal.Value, 8) : (byte)match.Groups["plain"].Value[0]]);
    }

    private FormatPart? GroupDirective()
    {
        if (at < format.Length && "<>=".Contains(format[at], StringComparison.Ordinal))
        {
            return new LinesPart(format[at++]);
        }

        return Condition();
    }

    private ContentsPart? LineContents() =>
        at < format.Length && format[at] is 'l' or 'L' ? new ContentsPart(format[at++] == 'L') : null;

    private ConditionalPart? Condition()
    {
        Match match = ConditionDirective.Match(format, at);
        if (!match.Success || Operand(match.Groups["left"].Value) is not { } left || Operand(match.Groups["right"].Value) is not { } right)
        {
            return null;
        }

        at += match.Length;
        return Branches(left, right);
    }

    private ConditionalPart Branches(FormatOperand left, FormatOperand right)
    {
        if (++depth > DeepestCondition)
        {
            throw new DiffTroubleException($"snip diff: conditions more than {DeepestCondition} deep are not read.\n");
        }

        List<FormatPart> then = Read(':', ends: true);
        List<FormatPart> otherwise = Skip(':') ? Read(')', ends: true) : [];
        Skip(')');
        depth--;
        return new ConditionalPart(left, right, then, otherwise);
    }

    private bool Skip(char expected)
    {
        bool there = at < format.Length && format[at] == expected;
        at += there ? 1 : 0;
        return there;
    }

    // A number too large to hold makes the condition no condition.
    private static FormatOperand? Operand(string written)
    {
        if (!char.IsAsciiDigit(written[0]))
        {
            return new FormatOperand(0, written[0]);
        }

        return long.TryParse(written, NumberStyles.None, CultureInfo.InvariantCulture, out long number)
            ? new FormatOperand(number, '\0')
            : null;
    }

    private NumberPart? Number()
    {
        Match match = NumberDirective.Match(format, at);
        if (!match.Success || !(group ? GroupLetters : LineLetters).Contains(match.Groups["letter"].Value, StringComparison.Ordinal))
        {
            return null;
        }

        at += match.Length;
        return Padded(SpecOf(match), match.Groups["letter"].Value[0]);
    }

    private static PrintfSpec SpecOf(Match match)
    {
        Group precision = match.Groups["precision"];
        return new PrintfSpec(
            match.Groups["flags"].Value,
            Size(match.Groups["width"].Value),
            precision.Success ? Size(precision.Value) : null,
            match.Groups["conversion"].Value[0]);
    }

    private NumberPart Padded(PrintfSpec spec, char letter)
    {
        padding = Math.Min(padding + spec.Padding, long.MaxValue / 2);
        return padding > MostPadding
            ? throw new DiffTroubleException($"snip diff: a format that pads to more than {MostPadding} columns is not written.\n")
            : new NumberPart(spec, letter);
    }

    // No digits are 0; more than a long holds are its largest.
    private static long Size(string digits)
    {
        if (digits.Length == 0)
        {
            return 0;
        }

        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out long size) ? size : long.MaxValue;
    }

}
