using System.Collections.Frozen;

namespace Snip.Eza.Render.Names.Icons;

/// <summary>The icons eza gives a directory by its whole name, matched in exact letter case.</summary>
/// <remarks>Measured from the pinned eza 0.23.5 binary (<c>eza -1a --icons=always</c> over one file or directory per name), never copied from eza's source; a name the measurement did not cover falls back to the default icon.</remarks>
internal static class IconsByDirectoryName
{
    /// <summary>The icon of each name eza gives its own icon.</summary>
    internal static readonly FrozenDictionary<string, string> Icons = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [".config"] = "\uE5FC",
        [".git"] = "\uE5FB",
        [".github"] = "\uE5FD",
        [".npm"] = "\uE5FA",
        [".ssh"] = "\U000F08AC",
        ["build"] = "\U000F19FC",
        ["config"] = "\uE5FC",
        ["Desktop"] = "\uF108",
        ["Documents"] = "\U000F0C82",
        ["Downloads"] = "\U000F024D",
        ["etc"] = "\uE5FC",
        ["hidden"] = "\U000F179E",
        ["home"] = "\U000F10B5",
        ["include"] = "\uE5FC",
        ["Mail"] = "\U000F01F0",
        ["Movies"] = "\U000F0FCE",
        ["Music"] = "\U000F1359",
        ["node_modules"] = "\uE5FA",
        ["Pictures"] = "\U000F024F",
        ["src"] = "\U000F08DE",
        ["Videos"] = "\uF03D",
        ["xbps.d"] = "\uE5FC",
    }.ToFrozenDictionary(StringComparer.Ordinal);
}
