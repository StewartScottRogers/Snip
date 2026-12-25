namespace Snip.Bat.Options;

/// <summary>bat's options after the config file, BAT_OPTS, the BAT_* variables and the command line are combined.</summary>
public sealed class BatOptions
{
    /// <summary>Gets a value indicating whether -A/--show-all was given.</summary>
    public bool ShowAll { get; internal set; }

    /// <summary>Gets the --nonprintable-notation value, or null.</summary>
    public BatNonprintableNotation? NonprintableNotation { get; internal set; }

    /// <summary>Gets the --binary value, or null.</summary>
    public BatBinaryBehavior? Binary { get; internal set; }

    /// <summary>Gets how many times -p/--plain was given (two or more also turn paging off, unless --paging=always comes after them).</summary>
    public int PlainCount { get; internal set; }

    /// <summary>Gets a value indicating whether -p/--plain was last given after --paging (or without it).</summary>
    public bool PlainGivenAfterPaging { get; internal set; }

    /// <summary>Gets the -l/--language value, or null.</summary>
    public string? Language { get; internal set; }

    /// <summary>Gets the --fallback-syntax (--fallback-language) value, or null.</summary>
    public string? FallbackSyntax { get; internal set; }

    /// <summary>Gets every -H/--highlight-line value, in order.</summary>
    public IList<string> HighlightLines { get; } = new List<string>();

    /// <summary>Gets every --file-name value, in order.</summary>
    public IList<string> FileNames { get; } = new List<string>();

    /// <summary>Gets a value indicating whether -d/--diff was given.</summary>
    public bool Diff { get; internal set; }

    /// <summary>Gets the --diff-context value, or null.</summary>
    public ulong? DiffContext { get; internal set; }

    /// <summary>Gets the --tabs value, or null.</summary>
    public ulong? Tabs { get; internal set; }

    /// <summary>Gets the --wrap value, or null.</summary>
    public BatWrapMode? Wrap { get; internal set; }

    /// <summary>Gets a value indicating whether -S/--chop-long-lines was given.</summary>
    public bool ChopLongLines { get; internal set; }

    /// <summary>Gets the --terminal-width (or BAT_WIDTH) value, or null.</summary>
    public BatTerminalWidth? TerminalWidth { get; internal set; }

    /// <summary>Gets a value indicating whether -n/--number was given.</summary>
    public bool Number { get; internal set; }

    /// <summary>Gets a value indicating whether -b/--number-nonblank was given.</summary>
    public bool NumberNonblank { get; internal set; }

    /// <summary>Gets a value indicating whether the command line itself, not a config file or BAT_OPTS, gave -n/--number or -b/--number-nonblank: only then does bat number lines it writes to a pipe.</summary>
    public bool NumbersFromCommandLine { get; internal set; }

    /// <summary>Gets the --color value, or null.</summary>
    public BatWhen? Color { get; internal set; }

    /// <summary>Gets the --italic-text value (true for always), or null.</summary>
    public bool? ItalicText { get; internal set; }

    /// <summary>Gets the --decorations value, or null.</summary>
    public BatWhen? Decorations { get; internal set; }

    /// <summary>Gets a value indicating whether -f/--force-colorization was given.</summary>
    public bool ForceColorization { get; internal set; }

    /// <summary>Gets the --paging value, or null.</summary>
    public BatWhen? Paging { get; internal set; }

    /// <summary>Gets a value indicating whether -P/--no-paging (or its alias --no-pager) was given.</summary>
    public bool NoPaging { get; internal set; }

    /// <summary>Gets the --pager value, or null.</summary>
    public string? Pager { get; internal set; }

    /// <summary>Gets every -m/--map-syntax value (glob:syntax), in order.</summary>
    public IList<string> MapSyntax { get; } = new List<string>();

    /// <summary>Gets every --ignored-suffix value, in order.</summary>
    public IList<string> IgnoredSuffixes { get; } = new List<string>();

    /// <summary>Gets the --theme value, or null.</summary>
    public string? Theme { get; internal set; }

    /// <summary>Gets the --theme-light value, or null.</summary>
    public string? ThemeLight { get; internal set; }

    /// <summary>Gets the --theme-dark value, or null.</summary>
    public string? ThemeDark { get; internal set; }

    /// <summary>Gets a value indicating whether --list-themes was given.</summary>
    public bool ListThemes { get; internal set; }

    /// <summary>Gets a value indicating whether -s/--squeeze-blank was given.</summary>
    public bool SqueezeBlank { get; internal set; }

    /// <summary>Gets the --squeeze-limit value, or null.</summary>
    public ulong? SqueezeLimit { get; internal set; }

    /// <summary>Gets the --strip-ansi value, or null.</summary>
    public BatWhen? StripAnsi { get; internal set; }

    /// <summary>Gets the --sanitize value, or null.</summary>
    public BatWhen? Sanitize { get; internal set; }

    /// <summary>Gets every --style value, in order (config file, BAT_STYLE, command line): a set of only '+' or '-' components modifies the one before it.</summary>
    public IList<string> Styles { get; } = new List<string>();

    /// <summary>Gets every -r/--line-range value, in order.</summary>
    public IList<string> LineRanges { get; } = new List<string>();

    /// <summary>Gets a value indicating whether -L/--list-languages was given.</summary>
    public bool ListLanguages { get; internal set; }

    /// <summary>Gets a value indicating whether -u/--unbuffered was given: no line numbers, and a line of standard input printed in the pieces it arrives in.</summary>
    public bool Unbuffered { get; internal set; }

    /// <summary>Gets the --completion value, or null.</summary>
    public BatCompletionShell? Completion { get; internal set; }

    /// <summary>Gets a value indicating whether --diagnostic was given.</summary>
    public bool Diagnostic { get; internal set; }

    /// <summary>Gets a value indicating whether -E/--quiet-empty was given.</summary>
    public bool QuietEmpty { get; internal set; }

    /// <summary>Gets a value indicating whether --acknowledgements was given.</summary>
    public bool Acknowledgements { get; internal set; }

    /// <summary>Gets a value indicating whether --set-terminal-title was given.</summary>
    public bool SetTerminalTitle { get; internal set; }

    /// <summary>Gets a value indicating whether -h or --help was given.</summary>
    public bool Help { get; internal set; }

    /// <summary>Gets a value indicating whether the help asked for was -h (the short help) rather than --help.</summary>
    public bool ShortHelp { get; internal set; }

    /// <summary>Gets a value indicating whether -V/--version was given; nothing after it was read or checked, as in bat.</summary>
    public bool Version { get; internal set; }

    /// <summary>Gets a value indicating whether the hidden --config-file was given.</summary>
    public bool ConfigFile { get; internal set; }

    /// <summary>Gets a value indicating whether the hidden --config-dir was given.</summary>
    public bool ConfigDir { get; internal set; }

    /// <summary>Gets a value indicating whether the hidden --cache-dir was given.</summary>
    public bool CacheDir { get; internal set; }

    /// <summary>Gets a value indicating whether the hidden --generate-config-file was given.</summary>
    public bool GenerateConfigFile { get; internal set; }

    /// <summary>Gets a value indicating whether the hidden --no-config was given.</summary>
    public bool NoConfig { get; internal set; }

    /// <summary>Gets a value indicating whether the hidden --no-custom-assets was given.</summary>
    public bool NoCustomAssets { get; internal set; }

    /// <summary>Gets the files to print, in order ('-' is standard input).</summary>
    public IList<string> Files { get; } = new List<string>();
}
