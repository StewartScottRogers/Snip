using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Rendering;

/// <summary>Chooses the style of each character of eza's permissions column.</summary>
/// <remarks>
/// Measured on eza 0.23.5 with <c>EZA_COLORS</c> setting every key apart. Windows (x64 release): the kind
/// character is <c>xx</c> for a file, <c>pi</c> for a symbolic link or junction, broken or not (never <c>ln</c>, which
/// paints its name), and the kind's style (<c>di</c>) otherwise; <c>a</c> is <c>fi</c>, <c>r</c> is <c>ur</c>,
/// <c>h</c> is <c>su</c>, <c>s</c> is <c>sf</c> and every <c>-</c> is <c>xx</c>. Unix (Linux x86_64 release under
/// WSL): the kind character is uncoloured for a file (<c>.</c>) and the kind's style otherwise (<c>di</c>, <c>ln</c>,
/// <c>pi</c>, <c>cd</c>);<c>r</c>/<c>w</c>/<c>x</c> are <c>ur</c>/<c>uw</c>/<c>ux</c> (<c>ue</c> for anything but a
/// file) for the user, <c>gr</c>/<c>gw</c>/<c>gx</c> for the group and <c>tr</c>/<c>tw</c>/<c>tx</c> for others; a
/// user <c>s</c> is <c>su</c> on a file and <c>sf</c> otherwise, and every other <c>s</c>, <c>S</c>, <c>t</c> and
/// <c>T</c> is <c>sf</c>; <c>-</c> is <c>xx</c>.
/// </remarks>
internal static class PermissionsCell
{
    private const string SpecialBits = "sStT";
    private const int UserExecuteIndex = 3;
    private static readonly Dictionary<char, string> AttributeKeys = new() { ['a'] = "fi", ['r'] = "ur", ['h'] = "su", ['s'] = "sf" };
    private static readonly string[] UnixKeys = ["ur", "uw", "ux", "gr", "gw", "gx", "tr", "tw", "tx"];

    /// <summary>Chooses the styles of the characters of a Windows attributes string such as <c>-ar--</c>.</summary>
    /// <param name="kind">The entry's kind.</param>
    /// <param name="attributes">The string from <see cref="PermissionsFormatter.FormatAttributes"/>.</param>
    /// <param name="theme">The theme.</param>
    /// <returns>Each character with its style.</returns>
    internal static (string Text, AnsiStyle Style)[] WindowsSpans(EntryKind kind, string attributes, EzaTheme theme) =>
    [
        (attributes[..1], WindowsKindStyle(kind, theme)),
        .. attributes[1..].Select(attribute => (attribute.ToString(), AttributeStyle(attribute, theme))),
    ];

    /// <summary>Chooses the styles of the characters of a Unix permissions string such as <c>.rw-r--r--</c>.</summary>
    /// <param name="kind">The entry's kind.</param>
    /// <param name="permissions">The string from <see cref="PermissionsFormatter.FormatUnix"/>.</param>
    /// <param name="theme">The theme.</param>
    /// <returns>Each character with its style.</returns>
    internal static (string Text, AnsiStyle Style)[] UnixSpans(EntryKind kind, string permissions, EzaTheme theme) =>
    [
        (permissions[..1], kind == EntryKind.File ? AnsiStyle.Plain : theme.KindStyle(kind)),
        .. Enumerable.Range(1, permissions.Length - 1).Select(index => (permissions[index].ToString(), BitStyle(kind, permissions[index], index, theme))),
    ];

    private static AnsiStyle WindowsKindStyle(EntryKind kind, EzaTheme theme) => kind switch
    {
        EntryKind.File => theme["xx"],
        EntryKind.Symlink => theme["pi"],
        _ => theme.KindStyle(kind),
    };

    private static AnsiStyle AttributeStyle(char attribute, EzaTheme theme) =>
        theme[AttributeKeys.GetValueOrDefault(attribute, "xx")];

    private static AnsiStyle BitStyle(EntryKind kind, char bit, int index, EzaTheme theme)
    {
        if (bit == '-')
        {
            return theme["xx"];
        }

        if (SpecialBits.Contains(bit, StringComparison.Ordinal))
        {
            return index == UserExecuteIndex && bit == 's' ? theme.SpecialBitStyle(kind) : theme["sf"];
        }

        return index == UserExecuteIndex ? theme.UserExecuteStyle(kind) : theme[UnixKeys[index - 1]];
    }
}
