using System.Globalization;

namespace Snip.Gdu.Options;

/// <summary>
/// The two long values of gdu's log, each a Go struct printed with <c>%+v</c>: the options as given
/// (<c>runtime flags</c>) and what the run makes of them (<c>settings</c>).
/// </summary>
public static class GduLogText
{
    // Go prints the address of a pattern or time filter in its memory; snip has no such address and only says there is one.
    private const string IsSet = "(set)";
    private const string IsNotSet = "<nil>";

    /// <summary>The options, every field of gdu's <c>app.Flags</c> in Go's order.</summary>
    /// <param name="options">The options.</param>
    public static string RuntimeFlags(GduOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return StructText(GduFlagsTree.Of(options));
    }

    /// <summary>The settings of the run, gdu's <c>config.Settings</c>.</summary>
    /// <param name="options">The options.</param>
    /// <param name="run">What the options do not say of the run.</param>
    public static string Settings(GduOptions options, GduRunFacts run)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(run);
        return $"{{Scan:{{{ScanText(options, run)}}} Display:{{{DisplayText(options, run)}}} "
            + Invariant($"Delete:{{Disabled:{Flag(options.NoDelete)} InBackground:{Flag(options.DeleteInBackground)} ")
            + $"InParallel:{Flag(options.DeleteInParallel)} TrashCommand:{options.TrashCommand}}} "
            + $"TUI:{{{TerminalUiText(options)}}} Export:{{Attributes:map[{AttributesText(options.OutputAttrs)}]}} "
            + $"Web:{{Listen:{options.WebListen} OpenBrowser:{Flag(options.WebOpen)} Browser:{options.WebBrowser} Cleanup:{{{CleanupText(options)}}}}}}}";
    }

    private static string ScanText(GduOptions options, GduRunFacts run)
    {
        bool hasTimeFilter = string.Concat(options.Since, options.Until, options.MaxAge, options.MinAge).Length > 0;
        return $"IgnoreDirs:{GoLogLine.ListValue(options.IgnoreDirs.Concat(run.IgnoredMountPoints))} IgnoreDirPattern:{(run.IgnoresByPattern ? IsSet : IsNotSet)} "
            + $"IgnoreHidden:{Flag(options.NoHidden)} IgnoreOtherFilesystems:{Flag(options.NoCross)} "
            + $"IncludeTypes:{GoLogLine.ListValue(options.Type)} ExcludeTypes:{GoLogLine.ListValue(options.ExcludeType)} "
            + $"TimeFilter:{(hasTimeFilter ? $"{IsSet} TimeLocation:Local" : $"{IsNotSet} TimeLocation:UTC")} "
            + Invariant($"MinSize:{options.MinSize} FollowSymlinks:{Flag(options.FollowSymlinks)} AnnexedSize:{Flag(options.ShowAnnexedSize)} ")
            + $"ExclusiveSize:{Flag(options.ExclusiveSize)} ArchiveBrowsing:{Flag(options.ArchiveBrowsing)}";
    }

    // Only the terminal UI has colours and progress when standard output is not a terminal.
    private static string DisplayText(GduOptions options, GduRunFacts run)
    {
        bool colours = !options.NoColor && (run.InTerminalUi || run.OutputIsTerminal);
        bool progress = !options.NoProgress && !run.InTerminalUi && run.OutputIsTerminal;
        return $"Colors:{Flag(colours)} Progress:{Flag(progress)} NoUnicode:{Flag(options.NoUnicode)} "
            + $"ApparentSize:{Flag(options.ShowApparentSize)} RelativeSize:{Flag(options.ShowRelativeSize)} "
            + $"SIPrefix:{Flag(options.Si)} NoPrefix:{Flag(options.NoPrefix)} FixedUnit:{(options.ShowInKib ? "k" : "")} "
            + $"ItemCount:{Flag(options.ShowItemCount)} MTime:{Flag(options.ShowMTime)} SymlinkTarget:{Flag(options.ShowSymlinkTarget)} "
            + $"CollapsePath:{Flag(options.CollapsePath)} SortBy:{FileText(options, "sorting.by")} SortOrder:{FileText(options, "sorting.order")} "
            + Invariant($"ReverseSort:{Flag(options.ReverseSort)} Top:{options.Top} Depth:{options.Depth} Summarize:{Flag(options.Summarize)}");
    }

    private static string TerminalUiText(GduOptions options) =>
        $"Style:{{{StyleText(options)}}} Shell:{options.Shell} NoViewFile:{Flag(options.NoViewFile)} NoSpawnShell:{Flag(options.NoSpawnShell)} "
        + $"NoConfirmQuit:{Flag(options.NoConfirmQuit)} CtrlCQuits:{Flag(options.CtrlCQuits)} "
        + $"ChangeCwd:{Flag(options.ChangeCwd)} BrowseParentDirs:{Flag(options.BrowseParentDirs)}";

    private static string StyleText(GduOptions options)
    {
        string Colour(string key) => GduFlagsTree.Colour(options, "style." + key);
        GduSettingValue Style(string key) => GduFlagsTree.FileOnly(options, "style." + key);
        return $"SelectedRowText:{Colour("selected-row.text-color")} SelectedRowBackground:{Colour("selected-row.background-color")} "
            + $"MarkedText:{Colour("marked.text-color")} MarkedBackground:{Colour("marked.background-color")} "
            + $"FooterText:{Colour("footer.text-color")} FooterBackground:{Colour("footer.background-color")} FooterNumber:{Colour("footer.number-color")} "
            + $"HeaderText:{Colour("header.text-color")} HeaderBackground:{Colour("header.background-color")} HeaderHidden:{Flag(Style("header.hidden").Bool)} "
            + $"ResultRowNumber:{Colour("result-row.number-color")} ResultRowDirectory:{Colour("result-row.directory-color")} "
            + Invariant($"CurrentItemNameMaxLen:{Style("progress-modal.current-item-path-max-len").Int} ")
            + $"ShowDiskProgressBar:{Flag(Style("progress-modal.show-disk-progress-bar").Bool)} "
            + $"OldSizeBar:{Flag(Style("use-old-size-bar").Bool || options.NoUnicode)} "
            + $"ShowBarPercentage:{Flag(Style("show-bar-percentage").Bool)} ShowItemCountBar:{Flag(Style("show-item-count-bar").Bool)}";
    }

    // A Go map is printed sorted by key.
    private static string AttributesText(string attributes) =>
        string.Join(' ', attributes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct().Order(StringComparer.Ordinal).Select(name => name + ":{}"));

    // The settings' own rule has one field more than the config file's, which gdu sets for its built-in rules only.
    private static string CleanupText(GduOptions options) =>
        $"Exclude:{GoLogLine.ListValue(GduFlagsTree.FileOnly(options, "cleanup.exclude").List)} "
        + $"Rules:{RulesText(GduFlagsTree.FileOnly(options, "cleanup.rules"), " safeWhenIgnored:false")}";

    private static string StructText(IReadOnlyList<GduFlagsNode> fields) =>
        $"{{{string.Join(' ', fields.Select(field => $"{field.GoName}:{(field.Kind is null ? StructText(field.Fields) : ValueText(field))}"))}}}";

    private static string ValueText(GduFlagsNode leaf) => leaf.Kind switch
    {
        GduSettingKind.Bool => Flag(leaf.Value.Bool),
        GduSettingKind.Int => leaf.Value.Int.ToString(CultureInfo.InvariantCulture),
        GduSettingKind.String => leaf.Value.Text,
        GduSettingKind.StringList => GoLogLine.ListValue(leaf.Value.List),
        _ => RulesText(leaf.Value, string.Empty),
    };

    private static string RulesText(GduSettingValue value, string end) => GoLogLine.ListValue(value.Rules.Select(rule => $"{{{RuleText(rule)}{end}}}"));

    private static string RuleText(IReadOnlyDictionary<string, GduSettingValue> rule) => string.Join(' ', GduFlagsTree.RuleFields.Select(field =>
    {
        GduSettingValue value = rule.GetValueOrDefault(field.Key, GduSettingValue.Zero);
        return $"{field.GoName}:{(field.Key == "markers" ? GoLogLine.ListValue(value.List) : value.Text)}";
    }));

    private static string FileText(GduOptions options, string key) => GduFlagsTree.FileOnly(options, key).Text;

    private static string Flag(bool value) => value ? "true" : "false";

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
