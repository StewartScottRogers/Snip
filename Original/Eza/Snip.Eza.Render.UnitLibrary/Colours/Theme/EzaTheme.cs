using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Colours.Theme;

/// <summary>
/// eza's colour theme: a replaceable table from <c>eza_colors(5)</c> keys (<c>di</c>, <c>ex</c>, <c>ur</c>, <c>nk</c>, <c>da</c> ...)
/// to <see cref="AnsiStyle"/>s, with the lookups that pick a key for a file name or a cell.
/// </summary>
/// <remarks>
/// <see cref="CreateDefault"/> holds eza 0.23.5's built-in theme, measured from the pinned binary on Linux and Windows with
/// <c>--color=always</c>. <c>LS_COLORS</c> and <c>EZA_COLORS</c> overlay it through the indexer. A key the default theme does
/// not set (<c>sp</c>, <c>xa</c>, <c>bl</c>, the Git and SELinux keys) reads as <see cref="AnsiStyle.Plain"/> until something sets it.
/// </remarks>
public sealed class EzaTheme
{
    private static readonly (string Key, string Codes)[] DefaultStyles =
    [
        ("di", "1;34"), ("ex", "1;32"), ("fi", ""), ("pi", "33"), ("so", "1;31"), ("bd", "1;33"), ("cd", "1;33"),
        ("ln", "36"), ("or", "31"), ("bO", "4"), ("lp", "36"), ("mp", "1;4;34"), ("cc", "31"),
        ("oc", "35"), ("ur", "1;33"), ("uw", "1;31"), ("ux", "1;4;32"), ("ue", "1;32"),
        ("gr", "33"), ("gw", "31"), ("gx", "32"), ("tr", "33"), ("tw", "31"), ("tx", "32"), ("su", "35"), ("sf", "35"),
        ("nb", "32"), ("nk", "1;32"), ("nm", "33"), ("ng", "31"), ("nt", "35"),
        ("ub", "32"), ("uk", "1;32"), ("um", "33"), ("ug", "31"), ("ut", "35"), ("df", "1;32"), ("ds", "32"),
        ("uu", "1;33"), ("uR", ""), ("un", ""), ("gu", "1;33"), ("gR", ""), ("gn", ""),
        ("lc", "1;31"), ("lm", "43;31"), ("xx", "1;90"), ("da", "34"), ("in", "35"), ("hd", "4"),
        ("im", "35"), ("vi", "1;35"), ("mu", "36"), ("lo", "1;36"), ("cr", "1;32"), ("do", "32"), ("co", "31"),
        ("tm", "2"), ("cm", "33"), ("bu", "1;4;33"), ("sc", "1;33"),
    ];

    // In FileClass order.
    private static readonly string[] FileClassKeys = ["im", "vi", "mu", "lo", "cr", "do", "co", "tm", "cm", "bu", "sc"];

    private static readonly string[] SizeNumberKeys = ["nb", "nk", "nm", "ng", "nt"];

    private static readonly string[] SizeUnitKeys = ["ub", "uk", "um", "ug", "ut"];

    private readonly Dictionary<string, AnsiStyle> styles = new(StringComparer.Ordinal);

    /// <summary>Gets or sets the style of one <c>eza_colors(5)</c> key; a key never set reads as <see cref="AnsiStyle.Plain"/>.</summary>
    /// <param name="key">The two-letter key, case-sensitive (<c>uR</c> is not <c>ur</c>).</param>
    /// <returns>The key's style.</returns>
    public AnsiStyle this[string key]
    {
        get => styles.GetValueOrDefault(key) ?? AnsiStyle.Plain;
        set => styles[key] = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets the keys the theme sets.</summary>
    public IReadOnlyCollection<string> Keys => styles.Keys;

    /// <summary>Creates a theme holding eza 0.23.5's default styles.</summary>
    /// <returns>A new theme, free to overlay.</returns>
    public static EzaTheme CreateDefault()
    {
        EzaTheme theme = new();
        foreach ((string key, string codes) in DefaultStyles)
        {
            theme[key] = AnsiStyle.FromCodes(codes);
        }

        return theme;
    }

    /// <summary>Returns the key of a <see cref="FileClass"/>: <c>im</c>, <c>vi</c>, <c>mu</c>, <c>lo</c>, <c>cr</c>, <c>do</c>, <c>co</c>, <c>tm</c>, <c>cm</c>, <c>bu</c> or <c>sc</c>.</summary>
    /// <param name="fileClass">The file class.</param>
    /// <returns>The key.</returns>
    public static string FileClassKey(FileClass fileClass) => FileClassKeys[(int)fileClass];

    /// <summary>Returns the key of an entry kind, as it colours a name and the first character of the permissions column.</summary>
    /// <param name="kind">The entry kind.</param>
    /// <returns><c>fi</c>, <c>di</c>, <c>ln</c>, <c>pi</c>, <c>so</c>, <c>cd</c> or <c>bd</c>.</returns>
    public static string KindKey(EntryKind kind) => kind switch
    {
        EntryKind.Directory => "di",
        EntryKind.Symlink => "ln",
        EntryKind.Pipe => "pi",
        EntryKind.Socket => "so",
        EntryKind.CharacterDevice => "cd",
        EntryKind.BlockDevice => "bd",
        _ => "fi",
    };

    /// <summary>Returns the style of an entry kind (the <see cref="KindKey"/>), as in the permissions column's first character.</summary>
    /// <param name="kind">The entry kind.</param>
    /// <returns>The style.</returns>
    public AnsiStyle KindStyle(EntryKind kind) => this[KindKey(kind)];

    /// <summary>
    /// Returns the style of an entry's name: its kind's for anything but a regular file; for a regular file <c>ex</c> when it is
    /// executable (which wins over its class: an executable <c>x.png</c> is <c>ex</c>), else its <see cref="FileClass"/>'s, else <c>fi</c>.
    /// </summary>
    /// <param name="kind">The entry kind.</param>
    /// <param name="isExecutable">Whether the entry is executable.</param>
    /// <param name="fileName">The entry's name, without its directory.</param>
    /// <returns>The style.</returns>
    public AnsiStyle FileNameStyle(EntryKind kind, bool isExecutable, string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (kind != EntryKind.File)
        {
            return KindStyle(kind);
        }

        if (isExecutable)
        {
            return this["ex"];
        }

        FileClass? fileClass = FileClassifier.Classify(fileName);
        return fileClass is null ? this["fi"] : this[FileClassKey(fileClass.Value)];
    }

    /// <summary>Returns the style of a user-execute bit: <c>ux</c> for a regular file, <c>ue</c> for any other kind.</summary>
    /// <param name="kind">The entry kind.</param>
    /// <returns>The style.</returns>
    public AnsiStyle UserExecuteStyle(EntryKind kind) => this[kind == EntryKind.File ? "ux" : "ue"];

    /// <summary>Returns the style of a setuid, setgid or sticky bit: <c>su</c> for a regular file, <c>sf</c> for any other kind.</summary>
    /// <param name="kind">The entry kind.</param>
    /// <returns>The style.</returns>
    public AnsiStyle SpecialBitStyle(EntryKind kind) => this[kind == EntryKind.File ? "su" : "sf"];

    /// <summary>Returns the style of a size's number by its magnitude: 0 below a kilo, 1 kilo, 2 mega, 3 giga, 4 and above tera (<c>nb</c> to <c>nt</c>).</summary>
    /// <param name="magnitude">The power of the size's unit: the prefix the size is shown with, or would be in binary units for <c>-B</c>.</param>
    /// <returns>The style.</returns>
    public AnsiStyle SizeNumberStyle(int magnitude) => this[SizeKey(SizeNumberKeys, magnitude)];

    /// <summary>Returns the style of a size's unit by its magnitude, as <see cref="SizeNumberStyle"/> does (<c>ub</c> to <c>ut</c>).</summary>
    /// <param name="magnitude">The power of the size's unit.</param>
    /// <returns>The style.</returns>
    public AnsiStyle SizeUnitStyle(int magnitude) => this[SizeKey(SizeUnitKeys, magnitude)];

    /// <summary>Returns the style of a user cell: <c>uu</c> for you, else <c>uR</c> for root, else <c>un</c>.</summary>
    /// <param name="isCurrentUser">Whether the user is the one running eza.</param>
    /// <param name="isRoot">Whether the user is root.</param>
    /// <returns>The style.</returns>
    public AnsiStyle UserStyle(bool isCurrentUser, bool isRoot) => this[isCurrentUser ? "uu" : isRoot ? "uR" : "un"];

    /// <summary>Returns the style of a group cell: <c>gu</c> for a group you belong to, else <c>gR</c> for root's, else <c>gn</c>.</summary>
    /// <param name="isMember">Whether the user running eza belongs to the group.</param>
    /// <param name="isRoot">Whether the group is root's.</param>
    /// <returns>The style.</returns>
    public AnsiStyle GroupStyle(bool isMember, bool isRoot) => this[isMember ? "gu" : isRoot ? "gR" : "gn"];

    /// <summary>Returns the style of a hard-link count: <c>lm</c> for a regular file with two or more, else <c>lc</c>.</summary>
    /// <param name="kind">The entry kind.</param>
    /// <param name="linkCount">The number of hard links.</param>
    /// <returns>The style.</returns>
    public AnsiStyle LinkCountStyle(EntryKind kind, long linkCount) => this[kind == EntryKind.File && linkCount >= 2 ? "lm" : "lc"];

    private static string SizeKey(string[] keys, int magnitude)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(magnitude);
        return keys[Math.Min(magnitude, keys.Length - 1)];
    }
}
