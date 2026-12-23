using System.Text.RegularExpressions;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Parses Linux's <c>/proc/self/mounts</c>: a line per mount, holding its source, path and type first, separated by spaces.
/// The kernel writes a space, tab, line feed or backslash inside a field as three octal digits (<c>\040</c>).
/// </summary>
internal static class LinuxMountTable
{
    private const int FieldsNeeded = 3;

    // Not a generated one: its code would count against the coverage and complexity gates.
    private static readonly Regex OctalEscape = new(@"\\([0-3][0-7]{2})", RegexOptions.CultureInvariant);

    /// <summary>Parses the table.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The mounts, in the file's order.</returns>
    public static IReadOnlyList<MountPoint> Parse(string text) =>
    [
        .. text.Split('\n')
            .Select(line => line.Split(' '))
            .Where(fields => fields.Length >= FieldsNeeded)
            .Select(fields => new MountPoint(Unescape(fields[1]), Unescape(fields[0]), Unescape(fields[2]))),
    ];

    private static string Unescape(string field) =>
        OctalEscape.Replace(field, match => ((char)Convert.ToInt32(match.Groups[1].Value, 8)).ToString());
}
