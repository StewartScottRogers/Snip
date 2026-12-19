using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvstat.Formatting;

/// <summary>
/// CPython 3.14's <c>locale.format_string</c> (<c>Lib/locale.py</c> lines 121-253) in the <c>en_US</c> locale (decimal
/// point <c>.</c>, thousands separator <c>,</c>, grouping <c>[3, 3, 0]</c>), and csvstat's <c>format_decimal</c>
/// over it (<c>csvkit/utilities/csvstat.py</c> lines 366-367).
/// </summary>
internal static class PythonLocaleFormat
{
    /// <summary><c>_percent_re</c> (locale.py lines 222-223).</summary>
    private static readonly Regex Percent = new(@"%(?:\((?<key>.*?)\))?(?<modifiers>[-#0-9 +*.hlL]*?)[eEfFgGdiouxXcrs%]", RegexOptions.CultureInvariant);

    /// <summary>
    /// Ports <c>format_decimal(d, f, no_grouping_separator)</c>:
    /// <c>locale.format_string(f, d, grouping=not no_grouping_separator).rstrip('0').rstrip('.')</c>.
    /// </summary>
    /// <param name="value">A finite decimal.</param>
    /// <param name="format">The <c>--decimal-format</c>.</param>
    /// <param name="noGroupingSeparator">Whether <c>-G</c> was given.</param>
    /// <returns>The text.</returns>
    /// <exception cref="PythonException">What <c>%</c> formatting raises for the format.</exception>
    public static string FormatDecimal(PythonDecimal value, string format, bool noGroupingSeparator) =>
        FormatString(format, value, !noGroupingSeparator).TrimEnd('0').TrimEnd('.');

    /// <summary>
    /// Ports <c>format_string(f, val, grouping)</c> for one value that is not a mapping or tuple: each <c>%</c>
    /// conversion the pattern finds becomes <c>%s</c>; a <c>%%</c> stands for <c>%</c>, the first other conversion
    /// formats the value (localized for <c>eEfFgGdiu</c>) and a second finds no value (<c>IndexError</c>); then the
    /// rewritten format is applied to those texts.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="value">The value.</param>
    /// <param name="grouping">Whether to group the digits.</param>
    /// <returns>The text.</returns>
    /// <exception cref="PythonException">What <c>%</c> formatting raises, or <c>IndexError</c>.</exception>
    public static string FormatString(string format, PythonDecimal value, bool grouping)
    {
        List<object> texts = [];
        int index = 0;
        foreach (Match percent in Percent.Matches(format))
        {
            if (percent.Value[^1] == '%')
            {
                texts.Add("%");
                continue;
            }

            if (index > 0)
            {
                throw new PythonException("IndexError", "tuple index out of range");
            }

            texts.Add(FormatOne(percent.Value, value, grouping));
            index += 1 + percent.Groups["modifiers"].Value.Count(character => character == '*');
        }

        return PythonPercentFormat.Format(Percent.Replace(format, "%s"), texts);
    }

    /// <summary>Ports <c>_format(percent, value, grouping)</c>: <c>percent % value</c>, localized for <c>eEfFgGdiu</c>.</summary>
    private static string FormatOne(string percent, PythonDecimal value, bool grouping)
    {
        string formatted = PythonPercentFormat.Format(percent, [value]);
        return grouping && "eEfFgGdiu".Contains(percent[^1], StringComparison.Ordinal) ? Localize(formatted) : formatted;
    }

    /// <summary>
    /// Ports <c>_localize(formatted, grouping=True)</c>: the part before the first <c>.</c> (or all of it) grouped, the
    /// decimal point <c>.</c> kept, and as much space padding stripped as separators were added.
    /// </summary>
    private static string Localize(string formatted)
    {
        int point = formatted.IndexOf('.', StringComparison.Ordinal);
        string whole = point < 0 ? formatted : formatted[..point];
        (string grouped, int separators) = Group(whole);
        string result = grouped + (point < 0 ? string.Empty : formatted[point..]);
        return separators != 0 ? StripPadding(result, separators) : result;
    }

    /// <summary>
    /// Ports <c>_group(s)</c>: trailing spaces set aside, then groups of three digits taken from the right until a
    /// character that is not a digit (a sign or space) remains; returns the text and the separators added
    /// (<c>len(groups) - 1</c>, -1 when there were no digits).
    /// </summary>
    private static (string Text, int Separators) Group(string text)
    {
        string stripped = text.TrimEnd(' ');
        string rightSpaces = text[stripped.Length..];
        text = stripped;
        List<string> groups = [];
        while (text.Length > 0 && char.IsAsciiDigit(text[^1]))
        {
            int take = Math.Min(3, text.Length);
            groups.Add(text[^take..]);
            text = text[..^take];
        }

        groups.Reverse();
        return (text + string.Join(',', groups) + rightSpaces, groups.Count - 1);
    }

    /// <summary>Ports <c>_strip_padding(s, amount)</c>: up to <paramref name="amount"/> spaces from the left, then the right (all of them when it is negative).</summary>
    private static string StripPadding(string text, int amount)
    {
        int left = 0;
        while (amount != 0 && text[left] == ' ')
        {
            left++;
            amount--;
        }

        int right = text.Length - 1;
        while (amount != 0 && text[right] == ' ')
        {
            right--;
            amount--;
        }

        return text[left..(right + 1)];
    }
}
