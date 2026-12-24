namespace Snip.Fd.Output;

/// <summary>
/// The colours fd 10.5.2 gives each entry, read from <c>LS_COLORS</c> or from fd's own table when <c>LS_COLORS</c> is
/// not set. It follows the <c>lscolors</c> 0.21.0 crate (ADR-0324): a two-letter key names a kind of entry, and a
/// regular file first takes the last <c>*suffix</c> entry its name ends with.
/// </summary>
public sealed class FdColourTable
{
    /// <summary>The entries that hold until <c>LS_COLORS</c>, or fd's own table, gives the same key.</summary>
    private const string BuiltInEntries = "ex=01;32:sg=30;43:su=37;41:di=01;34:st=37;44:ow=34;42:tw=30;42:ln=01;36:bd=01;33:cd=01;33:pi=33:so=01;35";

    private const string Normal = "no";
    private const string RegularFile = "fi";
    private const string Directory = "di";
    private const string Link = "ln";
    private const string OrphanedLink = "or";
    private const string Missing = "mi";
    private const string Executable = "ex";
    private const string SetUserId = "su";
    private const string SetGroupId = "sg";
    private const string HardLinked = "mh";
    private const string StickyOtherWritable = "tw";
    private const string OtherWritable = "ow";
    private const string Sticky = "st";

    private const int SetUserIdBit = 0x800;
    private const int SetGroupIdBit = 0x400;
    private const int StickyBit = 0x200;
    private const int ExecuteBits = 0x49;
    private const int OtherWriteBit = 0x2;

    private static readonly Dictionary<FdFileKind, string> SpecialFiles = new()
    {
        [FdFileKind.Pipe] = "pi",
        [FdFileKind.Socket] = "so",
        [FdFileKind.BlockDevice] = "bd",
        [FdFileKind.CharacterDevice] = "cd",
    };

    // An empty style is a key given a style that sets nothing: the entry is plain. A key with no style is not here.
    private readonly Dictionary<string, string> indicators = new(StringComparer.Ordinal);
    private readonly List<SuffixEntry> suffixes = [];
    private readonly HashSet<string> caseSensitiveSuffixes = new(StringComparer.Ordinal);
    private bool filesTakeNormal = true;

    private FdColourTable()
    {
    }

    /// <summary>Gets fd's own table, used when <c>LS_COLORS</c> is not set.</summary>
    public static FdColourTable FdDefault { get; } = Parse(FdColourDefaults.LsColors);

    /// <summary>Gets the SGR parameters for a result's parent and a directory's trailing separator, or <see langword="null"/> to print them plain.</summary>
    public string? DirectoryStyle => Painted(StyleOf(Directory));

    /// <summary>Chooses the table fd uses for a given <c>LS_COLORS</c> value.</summary>
    /// <param name="lsColors">The <c>LS_COLORS</c> environment variable, or <see langword="null"/> when it is not set.</param>
    /// <returns>fd's own table when <paramref name="lsColors"/> is <see langword="null"/>; otherwise the parsed value.</returns>
    public static FdColourTable FromLsColors(string? lsColors) => lsColors is null ? FdDefault : Parse(lsColors);

    /// <summary>Parses an <c>LS_COLORS</c> value: <c>key=style</c> entries separated by ':'.</summary>
    /// <param name="lsColors">The value to parse.</param>
    /// <returns>The table.</returns>
    public static FdColourTable Parse(string lsColors)
    {
        ArgumentNullException.ThrowIfNull(lsColors);
        FdColourTable table = new();
        foreach (string entry in (BuiltInEntries + ":" + lsColors).Split(':'))
        {
            table.AddEntry(entry);
        }

        table.MarkCaseSensitiveSuffixes();
        return table;
    }

    /// <summary>Gets the SGR parameters for an entry's name.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The SGR parameters, or <see langword="null"/> to print the name plain.</returns>
    public string? StyleFor(IFdColouredEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        string indicator = IndicatorFor(entry);
        if (indicator != RegularFile)
        {
            return Painted(StyleOf(indicator));
        }

        return entry.Name is string name ? Painted(StyleOfSuffix(name) ?? StyleOf(RegularFile)) : null;
    }

    private static string? Painted(string? style) => string.IsNullOrEmpty(style) ? null : style;

    private static string LowerAscii(string text) =>
        string.Create(text.Length, text, static (lowered, source) =>
        {
            for (int index = 0; index < lowered.Length; index++)
            {
                lowered[index] = char.IsAsciiLetterUpper(source[index]) ? char.ToLowerInvariant(source[index]) : source[index];
            }
        });

    private string IndicatorFor(IFdColouredEntry entry) => entry.Kind switch
    {
        FdFileKind.File => FileIndicator(entry),
        FdFileKind.Directory => DirectoryIndicator(entry),
        FdFileKind.Link => indicators.ContainsKey(OrphanedLink) && !entry.LinkLeadsSomewhere ? OrphanedLink : Link,
        _ => SpecialFiles.GetValueOrDefault(entry.Kind, Missing),
    };

    private string FileIndicator(IFdColouredEntry entry) =>
        FirstWithBits(entry, (SetUserId, SetUserIdBit), (SetGroupId, SetGroupIdBit), (Executable, ExecuteBits))
        ?? (indicators.ContainsKey(HardLinked) && entry.HardLinkCount > 1 ? HardLinked : RegularFile);

    private string DirectoryIndicator(IFdColouredEntry entry)
    {
        // "tw" needs both bits, the others any of theirs.
        if (indicators.ContainsKey(StickyOtherWritable) && (entry.Mode & (StickyBit | OtherWriteBit)) == (StickyBit | OtherWriteBit))
        {
            return StickyOtherWritable;
        }

        return FirstWithBits(entry, (OtherWritable, OtherWriteBit), (Sticky, StickyBit)) ?? Directory;
    }

    /// <summary>The first key that has a style and whose bits the entry has any of; the mode is asked for only when a key has a style.</summary>
    private string? FirstWithBits(IFdColouredEntry entry, params ReadOnlySpan<(string Indicator, int Bits)> choices)
    {
        foreach ((string indicator, int bits) in choices)
        {
            if (indicators.ContainsKey(indicator) && (entry.Mode & bits) != 0)
            {
                return indicator;
            }
        }

        return null;
    }

    private string? StyleOf(string indicator)
    {
        if (indicators.TryGetValue(indicator, out string? style)
            || (indicator == Missing && indicators.TryGetValue(OrphanedLink, out style)))
        {
            return style;
        }

        return indicator == RegularFile && !filesTakeNormal ? null : indicators.GetValueOrDefault(Normal);
    }

    private string? StyleOfSuffix(string name)
    {
        string lowered = LowerAscii(name);
        for (int index = suffixes.Count - 1; index >= 0; index--)
        {
            SuffixEntry entry = suffixes[index];
            if (name.EndsWith(entry.Suffix, StringComparison.Ordinal)
                || (lowered.EndsWith(entry.Lowered, StringComparison.Ordinal) && !caseSensitiveSuffixes.Contains(entry.Lowered)))
            {
                return entry.Style;
            }
        }

        return null;
    }

    private void AddEntry(string entry)
    {
        // Whatever follows a second '=' is dropped.
        string[] parts = entry.Split('=');
        if (parts.Length < 2)
        {
            return;
        }

        string key = parts[0];
        string? style = FdColourStyle.Parse(parts[1]);
        if (key.StartsWith('*'))
        {
            suffixes.Add(new SuffixEntry(key[1..], LowerAscii(key[1..]), style));
        }
        else
        {
            SetIndicator(key, style);
        }
    }

    private void SetIndicator(string key, string? style)
    {
        if (style is not null)
        {
            indicators[key] = style;
            return;
        }

        _ = indicators.Remove(key);
        filesTakeNormal &= key != RegularFile;
    }

    /// <summary>A suffix given in several capitalisations is compared exactly when their styles, the last of each, differ.</summary>
    private void MarkCaseSensitiveSuffixes()
    {
        IEnumerable<string> differing = suffixes
            .GroupBy(entry => entry.Lowered, StringComparer.Ordinal)
            .Where(group => group.GroupBy(entry => entry.Suffix, StringComparer.Ordinal).Select(same => same.Last().Style).Distinct(StringComparer.Ordinal).Skip(1).Any())
            .Select(group => group.Key);
        caseSensitiveSuffixes.UnionWith(differing);
    }

    private sealed record SuffixEntry(string Suffix, string Lowered, string? Style);
}
