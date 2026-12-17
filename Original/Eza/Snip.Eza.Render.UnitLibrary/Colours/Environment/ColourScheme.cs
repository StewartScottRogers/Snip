using System.Collections.Frozen;
using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Colours.Environment;

/// <summary>
/// eza's colours once <c>LS_COLORS</c> and <c>EZA_COLORS</c> (or <c>EXA_COLORS</c>) are laid over its default theme: the
/// <see cref="EzaTheme"/> their keys set, and the styles their globs give regular files by name.
/// </summary>
/// <remarks>
/// Measured on eza 0.23.5. Each variable is a list of <c>key=value</c> entries separated by <c>:</c>. An entry with no <c>=</c>, with
/// more than one, or with an empty value is ignored (<c>di=</c> keeps what came before). <c>LS_COLORS</c> knows only the keys
/// <c>di</c>, <c>ex</c>, <c>fi</c>, <c>pi</c>, <c>so</c>, <c>bd</c>, <c>cd</c>, <c>ln</c> and <c>or</c>; <c>EZA_COLORS</c> knows every key
/// <c>eza_colors(5)</c> lists but <c>ic</c>, and <c>sn</c> and <c>sb</c> set all five size number and size unit keys. Any other key,
/// <c>ur</c> in <c>LS_COLORS</c> or <c>ic</c> and <c>DI</c> anywhere, is a <see cref="NameGlob"/>, and an entry whose key is neither
/// is ignored. <c>LS_COLORS</c> is applied first and <c>EZA_COLORS</c> after it, so a later entry replaces an earlier one.
/// <c>EXA_COLORS</c> is read only when <c>EZA_COLORS</c> is unset (an empty <c>EZA_COLORS</c> still hides it). When that variable's
/// first entry is exactly <c>reset</c>, eza stops colouring regular files by their <see cref="FileClass"/> (they take <c>fi</c> unless
/// a glob matches) while every key keeps its style (<c>di</c>, <c>hd</c>, <c>da</c> and the size keys still colour as before);
/// <c>reset</c> anywhere else, in another case, or in <c>LS_COLORS</c>, does nothing.
/// </remarks>
public sealed class ColourScheme
{
    private static readonly FrozenSet<string> LsColorsKeys = FrozenSet.ToFrozenSet(
        ["di", "ex", "fi", "pi", "so", "bd", "cd", "ln", "or"], StringComparer.Ordinal);

    private static readonly FrozenSet<string> EzaColorsKeys = FrozenSet.ToFrozenSet(
    [
        "di", "ex", "fi", "pi", "so", "bd", "cd", "ln", "or",
        "oc", "ur", "uw", "ux", "ue", "gr", "gw", "gx", "tr", "tw", "tx", "su", "sf", "xa",
        "sn", "nb", "nk", "nm", "ng", "nt", "sb", "ub", "uk", "um", "ug", "ut", "df", "ds",
        "uu", "uR", "un", "gu", "gR", "gn", "lc", "lm",
        "ga", "gm", "gd", "gv", "gt", "gi", "gc", "Gm", "Go", "Gc", "Gd",
        "xx", "da", "in", "bl", "hd", "lp", "cc", "bO", "sp", "mp",
        "im", "vi", "mu", "lo", "cr", "do", "co", "tm", "cm", "bu", "sc",
        "Sn", "Su", "Sr", "St", "Sl", "ff",
    ], StringComparer.Ordinal);

    private static readonly string[] SizeNumberKeys = ["nb", "nk", "nm", "ng", "nt"];

    private static readonly string[] SizeUnitKeys = ["ub", "uk", "um", "ug", "ut"];

    private readonly List<(NameGlob Glob, AnsiStyle Style)> globStyles = [];

    private readonly HashSet<string> keysSet = new(StringComparer.Ordinal);

    private ColourScheme(bool classifiesFiles) => ClassifiesFiles = classifiesFiles;

    /// <summary>Gets the theme: eza's default with every key the variables set.</summary>
    public EzaTheme Theme { get; } = EzaTheme.CreateDefault();

    /// <summary>
    /// Gets whether a regular file is coloured by its <see cref="FileClass"/>: <see langword="false"/> after <c>reset</c>, when
    /// even a class key set again (<c>reset:sc=31</c>) leaves source code in <c>fi</c>.
    /// </summary>
    public bool ClassifiesFiles { get; }

    /// <summary>Lays the colour variables over eza's default theme.</summary>
    /// <param name="lsColors">The value of <c>LS_COLORS</c>, or <see langword="null"/> when it is unset.</param>
    /// <param name="ezaColors">The value of <c>EZA_COLORS</c>, or <see langword="null"/> when it is unset.</param>
    /// <param name="exaColors">The value of <c>EXA_COLORS</c>, or <see langword="null"/> when it is unset; read only when <paramref name="ezaColors"/> is unset.</param>
    /// <returns>The scheme.</returns>
    public static ColourScheme Create(string? lsColors, string? ezaColors, string? exaColors)
    {
        string[] ezaEntries = Entries(ezaColors ?? exaColors);
        ColourScheme scheme = new(classifiesFiles: !StartsWithReset(ezaEntries));
        scheme.Apply(Entries(lsColors), LsColorsKeys);
        scheme.Apply(ezaEntries, EzaColorsKeys);
        return scheme;
    }

    /// <summary>
    /// Returns whether a colour variable set <paramref name="key"/> (<c>sn</c> and <c>sb</c> count as setting the five keys they
    /// stand for); <c>--color-scale-mode=fixed</c> colours a size cell from a size key only when one did.
    /// </summary>
    /// <param name="key">The theme key, such as <c>nb</c>.</param>
    /// <returns><see langword="true"/> when <c>LS_COLORS</c>, <c>EZA_COLORS</c> or <c>EXA_COLORS</c> set the key.</returns>
    public bool SetsKey(string key) => keysSet.Contains(key);

    private static string[] Entries(string? variable) => variable?.Split(':') ?? [];

    private static bool StartsWithReset(string[] entries) => entries.Length > 0 && entries[0] == "reset";

    /// <summary>
    /// Returns the style of an entry's name: as <see cref="EzaTheme.FileNameStyle"/> gives it for anything but a regular file and
    /// for an executable file; for any other regular file the style of the last glob that matches its name, which wins over its
    /// file class and <c>fi</c>, else as the theme gives it.
    /// </summary>
    /// <param name="kind">The entry kind.</param>
    /// <param name="isExecutable">Whether the entry is executable.</param>
    /// <param name="fileName">The entry's name, without its directory.</param>
    /// <returns>The style.</returns>
    public AnsiStyle FileNameStyle(EntryKind kind, bool isExecutable, string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (kind == EntryKind.File && !isExecutable)
        {
            for (int index = globStyles.Count - 1; index >= 0; index--)
            {
                if (globStyles[index].Glob.IsMatch(fileName))
                {
                    return globStyles[index].Style;
                }
            }

            if (!ClassifiesFiles)
            {
                return Theme["fi"];
            }
        }

        return Theme.FileNameStyle(kind, isExecutable, fileName);
    }

    private void Apply(string[] entries, FrozenSet<string> keys)
    {
        foreach (string entry in entries)
        {
            string[] halves = entry.Split('=');
            if (halves.Length == 2 && halves[1].Length > 0)
            {
                Apply(halves[0], SgrValueParser.Parse(halves[1]), keys);
            }
        }
    }

    private void Apply(string key, AnsiStyle style, FrozenSet<string> keys)
    {
        if (keys.Contains(key))
        {
            foreach (string themeKey in ThemeKeys(key))
            {
                Theme[themeKey] = style;
                keysSet.Add(themeKey);
            }

            return;
        }

        NameGlob? glob = NameGlob.TryParse(key);
        if (glob is not null)
        {
            globStyles.Add((glob, style));
        }
    }

    private static string[] ThemeKeys(string key) => key switch
    {
        "sn" => SizeNumberKeys,
        "sb" => SizeUnitKeys,
        _ => [key],
    };
}
