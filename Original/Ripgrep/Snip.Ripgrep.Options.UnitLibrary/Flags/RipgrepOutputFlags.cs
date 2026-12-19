using static Snip.Ripgrep.Options.Flags.RipgrepFlag;

namespace Snip.Ripgrep.Options.Flags;

/// <summary>ripgrep's Output flags, as <c>rg --help</c> groups them, with their negations.</summary>
internal static class RipgrepOutputFlags
{
    private static readonly Dictionary<string, RipgrepColorChoice> ColorChoices = new(StringComparer.Ordinal)
    {
        ["never"] = RipgrepColorChoice.Never,
        ["auto"] = RipgrepColorChoice.Auto,
        ["always"] = RipgrepColorChoice.Always,
        ["ansi"] = RipgrepColorChoice.Ansi,
    };

    private static readonly Dictionary<string, RipgrepSortKey> SortChoices = new(StringComparer.Ordinal)
    {
        ["none"] = RipgrepSortKey.None,
        ["path"] = RipgrepSortKey.Path,
        ["modified"] = RipgrepSortKey.Modified,
        ["accessed"] = RipgrepSortKey.Accessed,
        ["created"] = RipgrepSortKey.Created,
    };

    /// <summary>The flags.</summary>
    public static IReadOnlyList<RipgrepFlag> All { get; } =
    [
        Valued("after-context", 'A', (s, v) => s with { AfterContext = RipgrepValueParsers.Number(v), Passthru = false }),
        Valued("before-context", 'B', (s, v) => s with { BeforeContext = RipgrepValueParsers.Number(v), Passthru = false }),
        Valued("context", 'C', (s, v) => s with { Context = RipgrepValueParsers.Number(v), Passthru = false }),
        Switch("passthru", null, s => s with { Passthru = true }),
        Switch("block-buffered", null, s => s with { BufferMode = RipgrepBufferMode.Block }),
        Switch("no-block-buffered", null, s => s with { BufferMode = RipgrepBufferMode.Auto }),
        Switch("line-buffered", null, s => s with { BufferMode = RipgrepBufferMode.Line }),
        Switch("no-line-buffered", null, s => s with { BufferMode = RipgrepBufferMode.Auto }),
        Switch("byte-offset", 'b', s => s with { ByteOffset = true }),
        Switch("no-byte-offset", null, s => s with { ByteOffset = false }),
        Valued("color", null, (s, v) => s with { Color = RipgrepValueParsers.Choice(v, ColorChoices) }),
        Valued("colors", null, (s, v) => s with { Colors = [.. s.Colors, RipgrepValueParsers.ColourSpec(v)] }),
        Switch("column", null, s => s with { Column = true }),
        Switch("no-column", null, s => s with { Column = false }),
        Valued("context-separator", null, (s, v) => s with { ContextSeparator = v }),
        Switch("no-context-separator", null, s => s with { ContextSeparator = null }),
        Valued("field-context-separator", null, (s, v) => s with { FieldContextSeparator = v }),
        Valued("field-match-separator", null, (s, v) => s with { FieldMatchSeparator = v }),
        Switch("heading", null, s => s with { Heading = true }),
        Switch("no-heading", null, s => s with { Heading = false }),
        Valued("hostname-bin", null, (s, v) => s with { HostnameBin = v }),
        Valued("hyperlink-format", null, (s, v) => s with { HyperlinkFormat = RipgrepValueParsers.HyperlinkFormat(v) }),
        Switch("include-zero", null, s => s with { IncludeZero = true }),
        Switch("no-include-zero", null, s => s with { IncludeZero = false }),
        Switch("line-number", 'n', s => s with { LineNumber = true }),
        Switch("no-line-number", 'N', s => s with { LineNumber = false }),
        Valued("max-columns", 'M', (s, v) => s with { MaxColumns = RipgrepValueParsers.Number(v) }),
        Switch("max-columns-preview", null, s => s with { MaxColumnsPreview = true }),
        Switch("no-max-columns-preview", null, s => s with { MaxColumnsPreview = false }),
        Switch("null", '0', s => s with { Null = true }),
        Switch("only-matching", 'o', s => s with { OnlyMatching = true }),
        Valued("path-separator", null, (s, v) => s with { PathSeparator = RipgrepValueParsers.PathSeparator(v) }),
        Switch("pretty", 'p', s => s with { Color = RipgrepColorChoice.Always, Heading = true, LineNumber = true }),
        Switch("quiet", 'q', s => s with { Quiet = true }),
        Valued("replace", 'r', (s, v) => s with { Replace = v }),
        Valued("sort", null, (s, v) => s with { Sort = new(RipgrepValueParsers.Choice(v, SortChoices), false) }),
        Valued("sortr", null, (s, v) => s with { Sort = new(RipgrepValueParsers.Choice(v, SortChoices), true) }),
        Switch("sort-files", null, s => s with { Sort = new(RipgrepSortKey.Path, false) }),
        Switch("no-sort-files", null, s => s with { Sort = null }),
        Switch("trim", null, s => s with { Trim = true }),
        Switch("no-trim", null, s => s with { Trim = false }),
        Switch("vimgrep", null, s => s with { Vimgrep = true }),
        Switch("with-filename", 'H', s => s with { WithFilename = true }),
        Switch("no-filename", 'I', s => s with { WithFilename = false }),
    ];
}
