namespace Snip.Miller.Verbs.Output;

/// <summary>
/// Names the files <c>split</c> writes, as mlr 6.24.0 does. A <c>-g</c> value comes from the data, so it is escaped as
/// Go's <c>url.QueryEscape</c> does, which leaves no separator in it: only the user's flags choose the folder, unless
/// <c>-e</c> turns that off.
/// </summary>
/// <param name="settings">The flags.</param>
/// <param name="suffix">The end of each name.</param>
/// <param name="textOf">Gives a value's text, a map or an array as JSON.</param>
internal sealed class SplitFileNames(SplitSettings settings, string suffix, Func<MillerValue, string> textOf)
{
    /// <summary>Names a file by its number: <c>split_53.csv</c>.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The path.</returns>
    public string OfNumber(long number) => this.InFolder($"{settings.Prefix}_{number}.{suffix}");

    /// <summary>Names the file for a record's <c>-g</c> values, <c>split_red_square.csv</c>, or <c>split_ungrouped.csv</c> when it lacks one of the fields.</summary>
    /// <param name="record">The record.</param>
    /// <param name="groupByNames">The <c>-g</c> fields.</param>
    /// <returns>The path.</returns>
    /// <exception cref="MillerTextTooLongException">The joined values, or their escaped text, are longer than a .NET string can be.</exception>
    public string OfGroup(MillerMap record, IReadOnlyList<string> groupByNames)
    {
        if (!groupByNames.All(record.Contains))
        {
            return this.InFolder($"{settings.Prefix}_ungrouped.{suffix}");
        }

        MillerJoinedText.ThrowIfTooLong(MillerJoinedText.LengthOf(groupByNames.Select(name => MillerValueString.LengthOf(record.Get(name))), settings.Joiner.Length));
        string values = string.Join(settings.Joiner, groupByNames.Select(name => textOf(record.Get(name))));
        string name = settings.EscapesValues ? QueryEscape(values) : values;
        string start = settings.Prefix.Length == 0 ? string.Empty : settings.Prefix + settings.Joiner;
        return this.InFolder($"{start}{name}.{suffix}");
    }

    /// <summary>Counts the characters escaping a text gives, without joining them.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The length of the escaped text.</returns>
    internal static long EscapedLengthOf(string text) => MillerTextEncoding.Characters(text).Sum(character => (long)Escaped(character).Length);

    private static string QueryEscape(string text)
    {
        MillerJoinedText.ThrowIfTooLong(EscapedLengthOf(text));
        return string.Concat(MillerTextEncoding.Characters(text).Select(Escaped));
    }

    // Go escapes bytes, so a byte that is not UTF-8 is written as itself (ADR-0420), not as the bytes of U+FFFD.
    private static string Escaped(string character) => character switch
    {
        " " => "+",
        _ when MillerTextEncoding.IsLoneByte(character[0]) => $"%{(byte)character[0]:X2}",
        _ => Uri.EscapeDataString(character),
    };

    private string InFolder(string name) => settings.Folder.Length == 0 ? name : GoFilePath.Join(settings.Folder, name);
}
