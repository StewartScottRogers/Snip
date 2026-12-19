namespace Snip.Gdu.Options;

/// <summary>
/// Every setting of gdu 6.0.0, translated from the flag definitions in <c>cmd/gdu/main.go</c> and
/// the YAML keys of <c>app.Flags</c>, plus cobra's <c>-h</c>, <c>--help</c>.
/// </summary>
internal static class GduSettings
{
    /// <summary>The settings, in the order <c>main.go</c> defines them.</summary>
    public static IReadOnlyList<GduSetting> All { get; } =
    [
        GduSetting.String("config-file", '\0', null, (o, v) => o with { ConfigFile = v }),
        GduSetting.String("log-file", 'l', "log-file", (o, v) => o with { LogFile = v }),
        GduSetting.String("output-file", 'o', "output-file", (o, v) => o with { OutputFile = v }),
        GduSetting.String("output-attrs", '\0', "output-attrs", (o, v) => o with { OutputAttrs = v }),
        GduSetting.String("input-file", 'f', "input-file", (o, v) => o with { InputFile = v }),
        GduSetting.Int("max-cores", 'm', "max-cores", (o, v) => o with { MaxCores = v }),
        GduSetting.Bool("sequential", '\0', "sequential-scanning", (o, v) => o with { Sequential = v }),
        GduSetting.Bool("version", 'v', null, (o, v) => o with { Version = v }),
        GduSetting.Bool("self-update", '\0', null, (o, v) => o with { SelfUpdate = v }),
        GduSetting.List("type", 'T', "type", o => o.Type, (o, v) => o with { Type = v }),
        GduSetting.List("exclude-type", 'E', "exclude-type", o => o.ExcludeType, (o, v) => o with { ExcludeType = v }),
        GduSetting.Int("min-size", '\0', "min-size", (o, v) => o with { MinSize = v }),
        GduSetting.List("ignore-dirs", 'i', "ignore-dirs", o => o.IgnoreDirs, (o, v) => o with { IgnoreDirs = v }),
        GduSetting.List("ignore-dirs-pattern", 'I', "ignore-dir-patterns", o => o.IgnoreDirsPattern, (o, v) => o with { IgnoreDirsPattern = v }),
        GduSetting.String("ignore-from", 'X', "ignore-from-file", (o, v) => o with { IgnoreFrom = v }),
        GduSetting.String("ignore-from-gitignore", 'G', "ignore-from-gitignore", (o, v) => o with { IgnoreFromGitignore = v }),
        GduSetting.Bool("no-hidden", 'H', "no-hidden", (o, v) => o with { NoHidden = v }),
        GduSetting.Bool("follow-symlinks", 'L', "follow-symlinks", (o, v) => o with { FollowSymlinks = v }),
        GduSetting.Bool("show-annexed-size", 'A', "show-annexed-size", (o, v) => o with { ShowAnnexedSize = v }),
        GduSetting.Bool("exclusive-size", '\0', "exclusive-size", (o, v) => o with { ExclusiveSize = v }),
        GduSetting.Bool("no-cross", 'x', "no-cross", (o, v) => o with { NoCross = v }),
        GduSetting.Bool("enable-profiling", '\0', "profiling", (o, v) => o with { EnableProfiling = v }),
        GduSetting.String("db", 'D', "db", (o, v) => o with { Db = v }),
        GduSetting.Bool("read-from-storage", 'r', "read-from-storage", (o, v) => o with { ReadFromStorage = v }),
        GduSetting.Bool("archive-browsing", '\0', "archive-browsing", (o, v) => o with { ArchiveBrowsing = v }),
        GduSetting.Bool("collapse-path", '\0', "collapse-path", (o, v) => o with { CollapsePath = v }),
        GduSetting.Bool("show-symlink-target", '\0', "show-symlink-target", (o, v) => o with { ShowSymlinkTarget = v }),
        GduSetting.Bool("show-disks", 'd', null, (o, v) => o with { ShowDisks = v }),
        GduSetting.Bool("show-apparent-size", 'a', "show-apparent-size", (o, v) => o with { ShowApparentSize = v }),
        GduSetting.Bool("show-relative-size", 'B', "show-relative-size", (o, v) => o with { ShowRelativeSize = v }),
        GduSetting.Bool("no-color", 'c', "no-color", (o, v) => o with { NoColor = v }),
        GduSetting.Bool("show-item-count", 'C', "show-item-count", (o, v) => o with { ShowItemCount = v }),
        GduSetting.Bool("show-mtime", 'M', "show-mtime", (o, v) => o with { ShowMTime = v }),
        GduSetting.Bool("non-interactive", 'n', "non-interactive", (o, v) => o with { NonInteractive = v }),
        GduSetting.Bool("interactive", '\0', "interactive", (o, v) => o with { Interactive = v }),
        GduSetting.Bool("no-progress", 'p', "no-progress", (o, v) => o with { NoProgress = v }),
        GduSetting.Bool("no-unicode", 'u', "no-unicode", (o, v) => o with { NoUnicode = v }),
        GduSetting.Bool("summarize", 's', "summarize", (o, v) => o with { Summarize = v }),
        GduSetting.Int("top", 't', "top", (o, v) => o with { Top = v }),
        GduSetting.Int("depth", '\0', "depth", (o, v) => o with { Depth = v }),
        GduSetting.Bool("si", '\0', "use-si-prefix", (o, v) => o with { Si = v }),
        GduSetting.Bool("no-prefix", '\0', "no-prefix", (o, v) => o with { NoPrefix = v }),
        GduSetting.Bool("show-in-kib", 'k', "show-in-kib", (o, v) => o with { ShowInKib = v }),
        GduSetting.Bool("reverse-sort", '\0', "reverse-sort", (o, v) => o with { ReverseSort = v }),
        GduSetting.Bool("mouse", '\0', "mouse", (o, v) => o with { Mouse = v }),
        GduSetting.Bool("no-delete", '\0', "no-delete", (o, v) => o with { NoDelete = v }),
        GduSetting.Bool("no-view-file", '\0', "no-view-file", (o, v) => o with { NoViewFile = v }),
        GduSetting.Bool("no-spawn-shell", '\0', "no-spawn-shell", (o, v) => o with { NoSpawnShell = v }),
        GduSetting.Bool("no-confirm-quit", '\0', "no-confirm-quit", (o, v) => o with { NoConfirmQuit = v }),
        GduSetting.Bool("ctrl-c-quits", '\0', "ctrl-c-quits", (o, v) => o with { CtrlCQuits = v }),
        GduSetting.String("trash-command", '\0', "trash-command", (o, v) => o with { TrashCommand = v }),
        GduSetting.String("shell", '\0', "shell", (o, v) => o with { Shell = v }),
        GduSetting.Bool("write-config", '\0', null, (o, v) => o with { WriteConfig = v }),
        GduSetting.String("since", '\0', "since", (o, v) => o with { Since = v }),
        GduSetting.String("until", '\0', "until", (o, v) => o with { Until = v }),
        GduSetting.String("max-age", '\0', "max-age", (o, v) => o with { MaxAge = v }),
        GduSetting.String("min-age", '\0', "min-age", (o, v) => o with { MinAge = v }),
        GduSetting.Bool("web", '\0', null, (o, v) => o with { Web = v }),
        GduSetting.String("web-listen", '\0', "web.listen", (o, v) => o with { WebListen = v }),
        GduSetting.Bool("web-open", '\0', "web.open-browser", (o, v) => o with { WebOpen = v }),
        GduSetting.Bool("help", 'h', null, (o, v) => o with { Help = v }),
        GduSetting.String(null, '\0', "web.browser", (o, v) => o with { WebBrowser = v }),
        GduSetting.Bool(null, '\0', "change-cwd", (o, v) => o with { ChangeCwd = v }),
        GduSetting.Bool(null, '\0', "delete-in-background", (o, v) => o with { DeleteInBackground = v }),
        GduSetting.Bool(null, '\0', "delete-in-parallel", (o, v) => o with { DeleteInParallel = v }),
        GduSetting.Bool(null, '\0', "browse-parent-dirs", (o, v) => o with { BrowseParentDirs = v }),
    ];

    /// <summary>Returns the setting whose long flag name is <paramref name="name"/>, or null.</summary>
    public static GduSetting? FindFlag(string name) => All.FirstOrDefault(setting => setting.FlagName == name);

    /// <summary>Returns the setting whose shorthand is <paramref name="shorthand"/>, or null.</summary>
    public static GduSetting? FindShorthand(char shorthand) =>
        shorthand == '\0' ? null : All.FirstOrDefault(setting => setting.Shorthand == shorthand);

    /// <summary>Returns the setting whose config key is <paramref name="key"/>, or null.</summary>
    public static GduSetting? FindConfigKey(string key) => All.FirstOrDefault(setting => setting.ConfigKey == key);
}
