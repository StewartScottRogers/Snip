namespace Snip.Gdu.Options;

/// <summary>
/// The options as gdu's <c>app.Flags</c> struct holds them, field by field in Go's order: the order of the config file
/// <c>--write-config</c> writes and of the log's <c>runtime flags</c>.
/// </summary>
internal static class GduFlagsTree
{
    /// <summary>The fields of one of <c>Cleanup.Rules</c>, by Go name, in Go's order.</summary>
    public static IReadOnlyList<(string GoName, string Key)> RuleFields { get; } =
    [
        ("Category", "category"), ("Confidence", "confidence"), ("Dir", "dir"), ("File", "file"),
        ("Path", "path"), ("Under", "under"), ("Markers", "markers"), ("Hint", "hint"),
    ];

    /// <summary>Every field with its value in <paramref name="options"/>, the terminal UI's default colours filled in.</summary>
    /// <param name="options">The options.</param>
    public static IReadOnlyList<GduFlagsNode> Of(GduOptions options) => [.. ScanAndListing(options), .. TerminalUiAndFilters(options)];

    /// <summary>A setting only the config file gives, or its default when no file gives it.</summary>
    /// <param name="options">The options.</param>
    /// <param name="key">The dotted config key.</param>
    public static GduSettingValue FileOnly(GduOptions options, string key) =>
        options.FileOnlySettings.TryGetValue(key, out GduSettingValue value) ? value : GduSettingValue.Zero with { Bool = key == "style.progress-modal.show-disk-progress-bar" };

    /// <summary>A colour, or gdu's default for one that is empty.</summary>
    /// <param name="options">The options.</param>
    /// <param name="key">The dotted config key.</param>
    public static string Colour(GduOptions options, string key)
    {
        string colour = FileOnly(options, key).Text;
        if (colour.Length > 0)
        {
            return colour;
        }

        return key switch
        {
            "style.footer.background-color" or "style.header.background-color" => "#2479D0",
            "style.footer.text-color" or "style.header.text-color" => "#000000",
            "style.footer.number-color" => "#FFFFFF",
            "style.result-row.number-color" => "#e67100",
            "style.result-row.directory-color" => "#3498db",
            _ => "",
        };
    }

    private static IReadOnlyList<GduFlagsNode> ScanAndListing(GduOptions o) =>
    [
        Style(o),
        GduFlagsNode.Struct(
            "Sorting",
            "sorting",
            GduFlagsNode.Text("By", "by", FileOnly(o, "sorting.by").Text),
            GduFlagsNode.Text("Order", "order", FileOnly(o, "sorting.order").Text)),
        GduFlagsNode.Text("CfgFile", null, o.ConfigFile),
        GduFlagsNode.Text("LogFile", "log-file", o.LogFile),
        GduFlagsNode.Text("InputFile", "input-file", o.InputFile),
        GduFlagsNode.Text("OutputFile", "output-file", o.OutputFile),
        GduFlagsNode.Text("OutputAttrs", "output-attrs", o.OutputAttrs),
        GduFlagsNode.Text("IgnoreFromFile", "ignore-from-file", o.IgnoreFrom),
        GduFlagsNode.Text("IgnoreFromGitignore", "ignore-from-gitignore", o.IgnoreFromGitignore),
        GduFlagsNode.List("IgnoreDirs", "ignore-dirs", o.IgnoreDirs),
        GduFlagsNode.List("IgnoreDirPatterns", "ignore-dir-patterns", o.IgnoreDirsPattern),
        GduFlagsNode.List("TypeFilter", "type", o.Type),
        GduFlagsNode.List("ExcludeTypeFilter", "exclude-type", o.ExcludeType),
        GduFlagsNode.Int("MaxCores", "max-cores", o.MaxCores),
        GduFlagsNode.Int("Top", "top", o.Top),
        GduFlagsNode.Int("Depth", "depth", o.Depth),
        GduFlagsNode.Bool("SequentialScanning", "sequential-scanning", o.Sequential),
        GduFlagsNode.Bool("ShowDisks", null, o.ShowDisks),
        GduFlagsNode.Bool("ShowApparentSize", "show-apparent-size", o.ShowApparentSize),
        GduFlagsNode.Bool("ShowRelativeSize", "show-relative-size", o.ShowRelativeSize),
        GduFlagsNode.Bool("ShowAnnexedSize", "show-annexed-size", o.ShowAnnexedSize),
        GduFlagsNode.Bool("ExclusiveSize", "exclusive-size", o.ExclusiveSize),
        GduFlagsNode.Bool("ShowVersion", null, o.Version),
        GduFlagsNode.Bool("SelfUpdate", null, o.SelfUpdate),
        GduFlagsNode.Bool("ShowItemCount", "show-item-count", o.ShowItemCount),
        GduFlagsNode.Bool("ShowMTime", "show-mtime", o.ShowMTime),
        GduFlagsNode.Bool("NoColor", "no-color", o.NoColor),
        GduFlagsNode.Bool("Mouse", "mouse", o.Mouse),
        GduFlagsNode.Bool("NonInteractive", "non-interactive", o.NonInteractive),
        GduFlagsNode.Bool("Interactive", "interactive", o.Interactive),
        GduFlagsNode.Bool("NoProgress", "no-progress", o.NoProgress),
        GduFlagsNode.Bool("NoUnicode", "no-unicode", o.NoUnicode),
        GduFlagsNode.Bool("NoCross", "no-cross", o.NoCross),
        GduFlagsNode.Bool("NoHidden", "no-hidden", o.NoHidden),
    ];

    private static IReadOnlyList<GduFlagsNode> TerminalUiAndFilters(GduOptions o) =>
    [
        GduFlagsNode.Bool("NoDelete", "no-delete", o.NoDelete),
        GduFlagsNode.Bool("NoViewFile", "no-view-file", o.NoViewFile),
        GduFlagsNode.Bool("NoSpawnShell", "no-spawn-shell", o.NoSpawnShell),
        GduFlagsNode.Bool("NoConfirmQuit", "no-confirm-quit", o.NoConfirmQuit),
        GduFlagsNode.Bool("FollowSymlinks", "follow-symlinks", o.FollowSymlinks),
        GduFlagsNode.Bool("Profiling", "profiling", o.EnableProfiling),
        GduFlagsNode.Bool("ReadFromStorage", "read-from-storage", o.ReadFromStorage),
        GduFlagsNode.Text("DbPath", "db", o.Db),
        GduFlagsNode.Bool("Summarize", "summarize", o.Summarize),
        GduFlagsNode.Bool("UseSIPrefix", "use-si-prefix", o.Si),
        GduFlagsNode.Bool("NoPrefix", "no-prefix", o.NoPrefix),
        GduFlagsNode.Bool("ShowInKiB", "show-in-kib", o.ShowInKib),
        GduFlagsNode.Bool("WriteConfig", null, o.WriteConfig),
        GduFlagsNode.Bool("ReverseSort", "reverse-sort", o.ReverseSort),
        GduFlagsNode.Bool("ChangeCwd", "change-cwd", o.ChangeCwd),
        GduFlagsNode.Bool("DeleteInBackground", "delete-in-background", o.DeleteInBackground),
        GduFlagsNode.Bool("DeleteInParallel", "delete-in-parallel", o.DeleteInParallel),
        GduFlagsNode.Text("TrashCommand", "trash-command", o.TrashCommand),
        GduFlagsNode.Text("Shell", "shell", o.Shell),
        GduFlagsNode.Text("Since", "since", o.Since),
        GduFlagsNode.Text("Until", "until", o.Until),
        GduFlagsNode.Text("MaxAge", "max-age", o.MaxAge),
        GduFlagsNode.Text("MinAge", "min-age", o.MinAge),
        GduFlagsNode.Int("MinSize", "min-size", o.MinSize),
        GduFlagsNode.Bool("ArchiveBrowsing", "archive-browsing", o.ArchiveBrowsing),
        GduFlagsNode.Bool("CollapsePath", "collapse-path", o.CollapsePath),
        GduFlagsNode.Bool("ShowSymlinkTarget", "show-symlink-target", o.ShowSymlinkTarget),
        GduFlagsNode.Bool("CtrlCQuits", "ctrl-c-quits", o.CtrlCQuits),
        GduFlagsNode.Bool("BrowseParentDirs", "browse-parent-dirs", o.BrowseParentDirs),
        GduFlagsNode.Bool("Web", null, o.Web),
        GduFlagsNode.Struct(
            "WebConfig",
            "web",
            GduFlagsNode.Text("Listen", "listen", o.WebListen),
            GduFlagsNode.Bool("OpenBrowser", "open-browser", o.WebOpen),
            GduFlagsNode.Text("Browser", "browser", o.WebBrowser)),
        GduFlagsNode.Struct(
            "Cleanup",
            "cleanup",
            GduFlagsNode.List("Exclude", "exclude", FileOnly(o, "cleanup.exclude").List),
            new GduFlagsNode("Rules", "rules", GduSettingKind.CleanupRules, FileOnly(o, "cleanup.rules"), [])),
    ];

    private static GduFlagsNode Style(GduOptions options)
    {
        GduFlagsNode StyleColour(string goName, string part, string key) => GduFlagsNode.Text(goName, key, Colour(options, $"style.{part}.{key}"));
        GduFlagsNode StyleFlag(string goName, string key) => GduFlagsNode.Bool(goName, key, FileOnly(options, "style." + key).Bool);
        GduFlagsNode Row(string goName, string part) =>
            GduFlagsNode.Struct(goName, part, StyleColour("TextColor", part, "text-color"), StyleColour("BackgroundColor", part, "background-color"));

        return GduFlagsNode.Struct(
            "Style",
            "style",
            GduFlagsNode.Struct(
                "Footer",
                "footer",
                StyleColour("TextColor", "footer", "text-color"),
                StyleColour("BackgroundColor", "footer", "background-color"),
                StyleColour("NumberColor", "footer", "number-color")),
            Row("SelectedRow", "selected-row"),
            Row("Marked", "marked"),
            GduFlagsNode.Struct(
                "ResultRow",
                "result-row",
                StyleColour("NumberColor", "result-row", "number-color"),
                StyleColour("DirectoryColor", "result-row", "directory-color")),
            GduFlagsNode.Struct(
                "Header",
                "header",
                StyleColour("TextColor", "header", "text-color"),
                StyleColour("BackgroundColor", "header", "background-color"),
                GduFlagsNode.Bool("Hidden", "hidden", FileOnly(options, "style.header.hidden").Bool)),
            GduFlagsNode.Struct(
                "ProgressModal",
                "progress-modal",
                GduFlagsNode.Int("CurrentItemNameMaxLen", "current-item-path-max-len", FileOnly(options, "style.progress-modal.current-item-path-max-len").Int),
                GduFlagsNode.Bool("ShowDiskProgressBar", "show-disk-progress-bar", FileOnly(options, "style.progress-modal.show-disk-progress-bar").Bool)),
            StyleFlag("UseOldSizeBar", "use-old-size-bar"),
            StyleFlag("ShowBarPercentage", "show-bar-percentage"),
            StyleFlag("ShowItemCountBar", "show-item-count-bar"));
    }
}
