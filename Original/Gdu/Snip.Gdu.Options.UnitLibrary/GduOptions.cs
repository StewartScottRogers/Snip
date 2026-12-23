using System.Collections.ObjectModel;

namespace Snip.Gdu.Options;

/// <summary>
/// Everything gdu 6.0.0's command line and config file set, one typed property per option. Each
/// property starts at gdu's own default; a list option the command line names replaces the
/// config file's list, and repeating it appends.
/// </summary>
public sealed record GduOptions
{
    /// <summary>The default of <c>--ignore-dirs</c>: <c>/proc,/dev,/sys,/run</c>.</summary>
    public static IReadOnlyList<string> DefaultIgnoreDirs { get; } = ["/proc", "/dev", "/sys", "/run"];

    /// <summary>The directories to scan, as given; empty means the current directory.</summary>
    public IReadOnlyList<string> Paths { get; init; } = [];

    /// <summary><c>-h</c>, <c>--help</c>: print the help text.</summary>
    public bool Help { get; init; }

    /// <summary><c>--config-file</c>: the user config file read, explicit or the default one.</summary>
    public string ConfigFile { get; init; } = "";

    /// <summary><c>-l</c>, <c>--log-file</c> (config <c>log-file</c>).</summary>
    public string LogFile { get; init; } = "/dev/null";

    /// <summary><c>-o</c>, <c>--output-file</c> (config <c>output-file</c>): export JSON there.</summary>
    public string OutputFile { get; init; } = "";

    /// <summary><c>--output-attrs</c> (config <c>output-attrs</c>): the JSON attributes to export.</summary>
    public string OutputAttrs { get; init; } = "";

    /// <summary><c>-f</c>, <c>--input-file</c> (config <c>input-file</c>): import JSON from there.</summary>
    public string InputFile { get; init; } = "";

    /// <summary><c>-m</c>, <c>--max-cores</c> (config <c>max-cores</c>).</summary>
    public long MaxCores { get; init; }

    /// <summary><c>--sequential</c> (config <c>sequential-scanning</c>).</summary>
    public bool Sequential { get; init; }

    /// <summary><c>-v</c>, <c>--version</c>: print the version.</summary>
    public bool Version { get; init; }

    /// <summary><c>--self-update</c>.</summary>
    public bool SelfUpdate { get; init; }

    /// <summary><c>-T</c>, <c>--type</c> (config <c>type</c>): file extensions to include.</summary>
    public IReadOnlyList<string> Type { get; init; } = [];

    /// <summary><c>-E</c>, <c>--exclude-type</c> (config <c>exclude-type</c>): file extensions to exclude.</summary>
    public IReadOnlyList<string> ExcludeType { get; init; } = [];

    /// <summary><c>--min-size</c> (config <c>min-size</c>): smallest file size counted, in bytes.</summary>
    public long MinSize { get; init; }

    /// <summary><c>-i</c>, <c>--ignore-dirs</c> (config <c>ignore-dirs</c>): paths to ignore.</summary>
    public IReadOnlyList<string> IgnoreDirs { get; init; } = DefaultIgnoreDirs;

    /// <summary><c>-I</c>, <c>--ignore-dirs-pattern</c> (config <c>ignore-dir-patterns</c>).</summary>
    public IReadOnlyList<string> IgnoreDirsPattern { get; init; } = [];

    /// <summary><c>-X</c>, <c>--ignore-from</c> (config <c>ignore-from-file</c>).</summary>
    public string IgnoreFrom { get; init; } = "";

    /// <summary><c>-G</c>, <c>--ignore-from-gitignore</c> (config <c>ignore-from-gitignore</c>).</summary>
    public string IgnoreFromGitignore { get; init; } = "";

    /// <summary><c>-H</c>, <c>--no-hidden</c> (config <c>no-hidden</c>).</summary>
    public bool NoHidden { get; init; }

    /// <summary><c>-L</c>, <c>--follow-symlinks</c> (config <c>follow-symlinks</c>).</summary>
    public bool FollowSymlinks { get; init; }

    /// <summary><c>-A</c>, <c>--show-annexed-size</c> (config <c>show-annexed-size</c>).</summary>
    public bool ShowAnnexedSize { get; init; }

    /// <summary><c>--exclusive-size</c> (config <c>exclusive-size</c>).</summary>
    public bool ExclusiveSize { get; init; }

    /// <summary><c>-x</c>, <c>--no-cross</c> (config <c>no-cross</c>).</summary>
    public bool NoCross { get; init; }

    /// <summary><c>--enable-profiling</c> (config <c>profiling</c>).</summary>
    public bool EnableProfiling { get; init; }

    /// <summary><c>-D</c>, <c>--db</c> (config <c>db</c>).</summary>
    public string Db { get; init; } = "";

    /// <summary><c>-r</c>, <c>--read-from-storage</c> (config <c>read-from-storage</c>).</summary>
    public bool ReadFromStorage { get; init; }

    /// <summary><c>--archive-browsing</c> (config <c>archive-browsing</c>).</summary>
    public bool ArchiveBrowsing { get; init; }

    /// <summary><c>--collapse-path</c> (config <c>collapse-path</c>).</summary>
    public bool CollapsePath { get; init; }

    /// <summary><c>--show-symlink-target</c> (config <c>show-symlink-target</c>).</summary>
    public bool ShowSymlinkTarget { get; init; }

    /// <summary><c>-d</c>, <c>--show-disks</c>.</summary>
    public bool ShowDisks { get; init; }

    /// <summary><c>-a</c>, <c>--show-apparent-size</c> (config <c>show-apparent-size</c>).</summary>
    public bool ShowApparentSize { get; init; }

    /// <summary><c>-B</c>, <c>--show-relative-size</c> (config <c>show-relative-size</c>).</summary>
    public bool ShowRelativeSize { get; init; }

    /// <summary><c>-c</c>, <c>--no-color</c> (config <c>no-color</c>).</summary>
    public bool NoColor { get; init; }

    /// <summary><c>-C</c>, <c>--show-item-count</c> (config <c>show-item-count</c>).</summary>
    public bool ShowItemCount { get; init; }

    /// <summary><c>-M</c>, <c>--show-mtime</c> (config <c>show-mtime</c>).</summary>
    public bool ShowMTime { get; init; }

    /// <summary><c>-n</c>, <c>--non-interactive</c> (config <c>non-interactive</c>).</summary>
    public bool NonInteractive { get; init; }

    /// <summary><c>--interactive</c> (config <c>interactive</c>).</summary>
    public bool Interactive { get; init; }

    /// <summary><c>-p</c>, <c>--no-progress</c> (config <c>no-progress</c>).</summary>
    public bool NoProgress { get; init; }

    /// <summary><c>-u</c>, <c>--no-unicode</c> (config <c>no-unicode</c>).</summary>
    public bool NoUnicode { get; init; }

    /// <summary><c>-s</c>, <c>--summarize</c> (config <c>summarize</c>).</summary>
    public bool Summarize { get; init; }

    /// <summary><c>-t</c>, <c>--top</c> (config <c>top</c>).</summary>
    public long Top { get; init; }

    /// <summary><c>--depth</c> (config <c>depth</c>).</summary>
    public long Depth { get; init; }

    /// <summary><c>--si</c> (config <c>use-si-prefix</c>).</summary>
    public bool Si { get; init; }

    /// <summary><c>--no-prefix</c> (config <c>no-prefix</c>).</summary>
    public bool NoPrefix { get; init; }

    /// <summary><c>-k</c>, <c>--show-in-kib</c> (config <c>show-in-kib</c>).</summary>
    public bool ShowInKib { get; init; }

    /// <summary><c>--reverse-sort</c> (config <c>reverse-sort</c>).</summary>
    public bool ReverseSort { get; init; }

    /// <summary><c>--mouse</c> (config <c>mouse</c>).</summary>
    public bool Mouse { get; init; }

    /// <summary><c>--no-delete</c> (config <c>no-delete</c>).</summary>
    public bool NoDelete { get; init; }

    /// <summary><c>--no-view-file</c> (config <c>no-view-file</c>).</summary>
    public bool NoViewFile { get; init; }

    /// <summary><c>--no-spawn-shell</c> (config <c>no-spawn-shell</c>).</summary>
    public bool NoSpawnShell { get; init; }

    /// <summary><c>--no-confirm-quit</c> (config <c>no-confirm-quit</c>).</summary>
    public bool NoConfirmQuit { get; init; }

    /// <summary><c>--ctrl-c-quits</c> (config <c>ctrl-c-quits</c>).</summary>
    public bool CtrlCQuits { get; init; }

    /// <summary><c>--trash-command</c> (config <c>trash-command</c>).</summary>
    public string TrashCommand { get; init; } = "";

    /// <summary><c>--shell</c> (config <c>shell</c>).</summary>
    public string Shell { get; init; } = "";

    /// <summary><c>--write-config</c>.</summary>
    public bool WriteConfig { get; init; }

    /// <summary><c>--since</c> (config <c>since</c>): a time filter value, parsed by <see cref="GduTimeFilter"/>.</summary>
    public string Since { get; init; } = "";

    /// <summary><c>--until</c> (config <c>until</c>): a time filter value.</summary>
    public string Until { get; init; } = "";

    /// <summary><c>--max-age</c> (config <c>max-age</c>): a time filter duration.</summary>
    public string MaxAge { get; init; } = "";

    /// <summary><c>--min-age</c> (config <c>min-age</c>): a time filter duration.</summary>
    public string MinAge { get; init; } = "";

    /// <summary><c>--web</c>.</summary>
    public bool Web { get; init; }

    /// <summary><c>--web-listen</c> (config <c>web.listen</c>).</summary>
    public string WebListen { get; init; } = "";

    /// <summary><c>--web-open</c> (config <c>web.open-browser</c>), on by default.</summary>
    public bool WebOpen { get; init; } = true;

    /// <summary>Config <c>web.browser</c>: the browser the web UI opens.</summary>
    public string WebBrowser { get; init; } = "";

    /// <summary>Config <c>change-cwd</c>, which no flag sets.</summary>
    public bool ChangeCwd { get; init; }

    /// <summary>Config <c>delete-in-background</c>, which no flag sets.</summary>
    public bool DeleteInBackground { get; init; }

    /// <summary>Config <c>delete-in-parallel</c>, which no flag sets.</summary>
    public bool DeleteInParallel { get; init; }

    /// <summary>Config <c>browse-parent-dirs</c>, which no flag sets.</summary>
    public bool BrowseParentDirs { get; init; }

    /// <summary>Config <c>sorting.by</c>, which no flag sets: what the listing is sorted by, empty when no file says.</summary>
    public string SortBy => GduFlagsTree.FileOnly(this, "sorting.by").Text;

    /// <summary>Config <c>sorting.order</c>, which no flag sets: any text, empty when no file says.</summary>
    public string SortOrder => GduFlagsTree.FileOnly(this, "sorting.order").Text;

    /// <summary>
    /// The settings only a config file gives (<c>style</c>, <c>sorting</c>, <c>cleanup</c>), by dotted key, those a file gives:
    /// for the terminal UI, <c>--write-config</c> and the log.
    /// </summary>
    internal IReadOnlyDictionary<string, GduSettingValue> FileOnlySettings { get; init; } = ReadOnlyDictionary<string, GduSettingValue>.Empty;

    /// <summary>A colour of the config file's <c>style</c> as written there, or gdu's default when no file gives one.</summary>
    /// <param name="key">The key beneath <c>style</c>, such as <c>footer.text-color</c>.</param>
    /// <returns>The colour; empty when gdu has no default in its settings.</returns>
    public string StyleColour(string key) => GduFlagsTree.Colour(this, "style." + key);

    /// <summary>Whether a switch of the config file's <c>style</c> is on.</summary>
    /// <param name="key">The key beneath <c>style</c>, such as <c>header.hidden</c>.</param>
    public bool StyleFlag(string key) => GduFlagsTree.FileOnly(this, "style." + key).Bool;
}
