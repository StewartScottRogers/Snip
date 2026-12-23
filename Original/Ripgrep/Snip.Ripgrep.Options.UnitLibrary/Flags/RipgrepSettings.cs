namespace Snip.Ripgrep.Options.Flags;

/// <summary>
/// Every ripgrep 16.0.0 flag as parsed from <c>RIPGREP_CONFIG_PATH</c> and the command line,
/// with ripgrep's defaults. Values other parts validate (encodings, file types, separators'
/// escapes) are kept as given; colour specs and hyperlink formats are checked as rg checks them
/// while parsing, and kept as given.
/// </summary>
public sealed record RipgrepSettings
{
    /// <summary>The settings before any flag: ripgrep's defaults.</summary>
    public static RipgrepSettings Defaults { get; } = new();

    // Input

    /// <summary>The <c>-e</c> and <c>-f</c> flags in command-line order.</summary>
    public IReadOnlyList<RipgrepPatternSource> PatternSources { get; init; } = [];

    /// <summary>The positional pattern, when no <c>-e</c> or <c>-f</c> was given; otherwise <see langword="null"/>.</summary>
    public string? Pattern { get; init; }

    /// <summary>The paths to search and the <c>--in</c>/<c>--in0</c> files, in command-line order.</summary>
    public IReadOnlyList<RipgrepPathSource> PathSources { get; init; } = [];

    /// <summary><c>--pre</c>: the preprocessor command, or <see langword="null"/> (<c>--no-pre</c>).</summary>
    public string? Preprocessor { get; init; }

    /// <summary><c>--pre-glob</c>: the globs that choose which files go through the preprocessor.</summary>
    public IReadOnlyList<string> PreprocessorGlobs { get; init; } = [];

    /// <summary><c>-z/--search-zip</c>.</summary>
    public bool SearchZip { get; init; }

    // Search

    /// <summary><c>-s</c>, <c>-i</c>, <c>-S</c>: the last one given wins.</summary>
    public RipgrepCaseMode CaseMode { get; init; } = RipgrepCaseMode.Sensitive;

    /// <summary><c>--crlf</c>.</summary>
    public bool Crlf { get; init; }

    /// <summary><c>--dfa-size-limit</c> in bytes.</summary>
    public ulong? DfaSizeLimit { get; init; }

    /// <summary><c>-E/--encoding</c> as given, or <see langword="null"/> (<c>--no-encoding</c>).</summary>
    public string? Encoding { get; init; }

    /// <summary><c>--engine</c>, <c>-P</c>, <c>--auto-hybrid-regex</c> and their negations.</summary>
    public RipgrepEngineChoice Engine { get; init; } = RipgrepEngineChoice.Default;

    /// <summary><c>-F/--fixed-strings</c>.</summary>
    public bool FixedStrings { get; init; }

    /// <summary><c>-v/--invert-match</c>.</summary>
    public bool InvertMatch { get; init; }

    /// <summary><c>-x/--line-regexp</c>.</summary>
    public bool LineRegexp { get; init; }

    /// <summary><c>--max-bytes</c>.</summary>
    public ulong? MaxBytes { get; init; }

    /// <summary><c>-m/--max-count</c>.</summary>
    public ulong? MaxCount { get; init; }

    /// <summary><c>--mmap</c> (<see langword="true"/>), <c>--no-mmap</c> (<see langword="false"/>), or <see langword="null"/> for ripgrep's choice.</summary>
    public bool? Mmap { get; init; }

    /// <summary><c>-U/--multiline</c>.</summary>
    public bool Multiline { get; init; }

    /// <summary><c>--multiline-dotall</c>.</summary>
    public bool MultilineDotall { get; init; }

    /// <summary><c>--no-unicode</c> or <c>--no-pcre2-unicode</c>, for either engine (<c>--unicode</c> or <c>--pcre2-unicode</c> turns it off).</summary>
    public bool NoUnicode { get; init; }

    /// <summary><c>--null-data</c>.</summary>
    public bool NullData { get; init; }

    /// <summary><c>--regex-size-limit</c> in bytes.</summary>
    public ulong? RegexSizeLimit { get; init; }

    /// <summary><c>--stop-on-nonmatch</c>.</summary>
    public bool StopOnNonmatch { get; init; }

    /// <summary><c>-a/--text</c>.</summary>
    public bool Text { get; init; }

    /// <summary><c>-j/--threads</c>; <see langword="null"/> leaves it to <c>RIPGREP_THREADS</c> and heuristics.</summary>
    public ulong? Threads { get; init; }

    /// <summary><c>-w/--word-regexp</c>.</summary>
    public bool WordRegexp { get; init; }

    // Filter

    /// <summary><c>--binary</c>, or a third <c>-u</c>.</summary>
    public bool Binary { get; init; }

    /// <summary><c>-L/--follow</c>.</summary>
    public bool Follow { get; init; }

    /// <summary><c>-g/--glob</c> and <c>-G/--glob-not</c> in order; a <c>-G</c> glob is stored with a leading <c>!</c>.</summary>
    public IReadOnlyList<string> Globs { get; init; } = [];

    /// <summary><c>--iglob</c>: case-insensitive globs.</summary>
    public IReadOnlyList<string> CaseInsensitiveGlobs { get; init; } = [];

    /// <summary><c>--glob-case-insensitive</c>.</summary>
    public bool GlobCaseInsensitive { get; init; }

    /// <summary><c>-./--hidden</c>, or a second <c>-u</c>.</summary>
    public bool Hidden { get; init; }

    /// <summary><c>--ignore-file</c>: extra ignore files, in order.</summary>
    public IReadOnlyList<string> IgnoreFiles { get; init; } = [];

    /// <summary><c>--ignore-file-case-insensitive</c>.</summary>
    public bool IgnoreFileCaseInsensitive { get; init; }

    /// <summary><c>-d/--max-depth</c>.</summary>
    public ulong? MaxDepth { get; init; }

    /// <summary><c>--max-filesize</c> in bytes.</summary>
    public ulong? MaxFilesize { get; init; }

    /// <summary><c>--no-ignore-dot</c>, <c>--no-ignore</c> or a first <c>-u</c> (<c>--ignore-dot</c> or <c>--ignore</c> turns it off).</summary>
    public bool NoIgnoreDot { get; init; }

    /// <summary><c>--no-ignore-exclude</c>, <c>--no-ignore</c> or a first <c>-u</c> (<c>--ignore-exclude</c> or <c>--ignore</c> turns it off).</summary>
    public bool NoIgnoreExclude { get; init; }

    /// <summary><c>--no-ignore-files</c> (<c>--ignore-files</c> turns it off).</summary>
    public bool NoIgnoreFiles { get; init; }

    /// <summary><c>--no-ignore-global</c>, <c>--no-ignore</c> or a first <c>-u</c> (<c>--ignore-global</c> or <c>--ignore</c> turns it off).</summary>
    public bool NoIgnoreGlobal { get; init; }

    /// <summary><c>--no-ignore-parent</c>, <c>--no-ignore</c> or a first <c>-u</c> (<c>--ignore-parent</c> or <c>--ignore</c> turns it off).</summary>
    public bool NoIgnoreParent { get; init; }

    /// <summary><c>--no-ignore-vcs</c>, <c>--no-ignore</c> or a first <c>-u</c> (<c>--ignore-vcs</c> or <c>--ignore</c> turns it off).</summary>
    public bool NoIgnoreVcs { get; init; }

    /// <summary><c>--no-require-git</c> (<c>--require-git</c> turns it off).</summary>
    public bool NoRequireGit { get; init; }

    /// <summary><c>--one-file-system</c>.</summary>
    public bool OneFileSystem { get; init; }

    /// <summary><c>-t</c>, <c>-T</c>, <c>--type-add</c> and <c>--type-clear</c> in order, unparsed.</summary>
    public IReadOnlyList<RipgrepTypeChange> TypeChanges { get; init; } = [];

    /// <summary>How many <c>-u/--unrestricted</c> flags were given (at most 3).</summary>
    public int Unrestricted { get; init; }

    // Output

    /// <summary><c>-A/--after-context</c>.</summary>
    public ulong? AfterContext { get; init; }

    /// <summary><c>-B/--before-context</c>.</summary>
    public ulong? BeforeContext { get; init; }

    /// <summary><c>-C/--context</c>: the default for whichever of <see cref="AfterContext"/> and <see cref="BeforeContext"/> is not given, whatever the order.</summary>
    public ulong? Context { get; init; }

    /// <summary><c>--passthru</c>; a later <c>-A</c>, <c>-B</c> or <c>-C</c> turns it off.</summary>
    public bool Passthru { get; init; }

    /// <summary><c>--line-buffered</c>, <c>--block-buffered</c> and their negations.</summary>
    public RipgrepBufferMode BufferMode { get; init; } = RipgrepBufferMode.Auto;

    /// <summary><c>-b/--byte-offset</c>.</summary>
    public bool ByteOffset { get; init; }

    /// <summary><c>--color</c>, or <c>always</c> from <c>-p</c>.</summary>
    public RipgrepColorChoice Color { get; init; } = RipgrepColorChoice.Auto;

    /// <summary><c>--colors</c> specs in order, as given; each was checked with <c>UserColourSpec.Parse</c> when parsed.</summary>
    public IReadOnlyList<string> Colors { get; init; } = [];

    /// <summary><c>--column</c> (<see langword="true"/>), <c>--no-column</c> (<see langword="false"/>), or <see langword="null"/> for the default.</summary>
    public bool? Column { get; init; }

    /// <summary><c>--context-separator</c> as given, escapes unprocessed; <see langword="null"/> after <c>--no-context-separator</c>.</summary>
    public string? ContextSeparator { get; init; } = "--";

    /// <summary><c>--field-context-separator</c> as given, escapes unprocessed.</summary>
    public string FieldContextSeparator { get; init; } = "-";

    /// <summary><c>--field-match-separator</c> as given, escapes unprocessed.</summary>
    public string FieldMatchSeparator { get; init; } = ":";

    /// <summary><c>--heading</c>, <c>-p</c> (<see langword="true"/>), <c>--no-heading</c> (<see langword="false"/>), or <see langword="null"/> for the default.</summary>
    public bool? Heading { get; init; }

    /// <summary><c>--hostname-bin</c>.</summary>
    public string? HostnameBin { get; init; }

    /// <summary><c>--hyperlink-format</c> as given; it was checked with <c>HyperlinkFormat.Parse</c> when parsed.</summary>
    public string? HyperlinkFormat { get; init; }

    /// <summary><c>--include-zero</c>.</summary>
    public bool IncludeZero { get; init; }

    /// <summary><c>-n</c>, <c>-p</c> (<see langword="true"/>), <c>-N/--no-line-number</c> (<see langword="false"/>), or <see langword="null"/> for the default.</summary>
    public bool? LineNumber { get; init; }

    /// <summary><c>-M/--max-columns</c>.</summary>
    public ulong? MaxColumns { get; init; }

    /// <summary><c>--max-columns-preview</c>.</summary>
    public bool MaxColumnsPreview { get; init; }

    /// <summary><c>-0/--null</c>.</summary>
    public bool Null { get; init; }

    /// <summary><c>-o/--only-matching</c>.</summary>
    public bool OnlyMatching { get; init; }

    /// <summary><c>--path-separator</c>: one byte, or empty for the platform's own.</summary>
    public string? PathSeparator { get; init; }

    /// <summary><c>-q/--quiet</c>.</summary>
    public bool Quiet { get; init; }

    /// <summary><c>-r/--replace</c>.</summary>
    public string? Replace { get; init; }

    /// <summary><c>--sort</c>, <c>--sortr</c> or <c>--sort-files</c>; <see langword="null"/> when none was given or after <c>--no-sort-files</c>.</summary>
    public RipgrepSort? Sort { get; init; }

    /// <summary><c>--trim</c>.</summary>
    public bool Trim { get; init; }

    /// <summary><c>--vimgrep</c>.</summary>
    public bool Vimgrep { get; init; }

    /// <summary><c>-H/--with-filename</c> (<see langword="true"/>), <c>-I/--no-filename</c> (<see langword="false"/>), or <see langword="null"/> for the default.</summary>
    public bool? WithFilename { get; init; }

    // Output modes, logging and other behaviours

    /// <summary><c>-c</c>, <c>--count-matches</c>, <c>-l</c>, <c>--files-without-match</c>, <c>--json</c>: the last one wins.</summary>
    public RipgrepSearchMode SearchMode { get; init; } = RipgrepSearchMode.Standard;

    /// <summary><c>--debug</c>.</summary>
    public bool Debug { get; init; }

    /// <summary><c>--trace</c>.</summary>
    public bool Trace { get; init; }

    /// <summary><c>--no-ignore-messages</c> (<c>--ignore-messages</c> turns it off).</summary>
    public bool NoIgnoreMessages { get; init; }

    /// <summary><c>--no-messages</c> (<c>--messages</c> turns it off).</summary>
    public bool NoMessages { get; init; }

    /// <summary><c>--stats</c>.</summary>
    public bool Stats { get; init; }

    /// <summary><c>--no-config</c>: <c>RIPGREP_CONFIG_PATH</c> is not read.</summary>
    public bool NoConfig { get; init; }

    /// <summary><c>--files</c>, <c>--type-list</c> or <c>--generate</c>.</summary>
    public RipgrepRunMode RunMode { get; init; } = RipgrepRunMode.Search;

    /// <summary><c>--generate</c>'s kind, when <see cref="RunMode"/> is <see cref="RipgrepRunMode.Generate"/>.</summary>
    public RipgrepGenerateKind? GenerateKind { get; init; }

    /// <summary><c>-h</c>, <c>--help</c>, <c>-V</c>, <c>--version</c> or <c>--pcre2-version</c>.</summary>
    public RipgrepSpecialMode SpecialMode { get; init; } = RipgrepSpecialMode.None;
}
