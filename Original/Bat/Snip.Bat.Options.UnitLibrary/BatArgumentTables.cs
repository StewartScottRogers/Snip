namespace Snip.Bat.Options;

/// <summary>bat 0.27.0's clap commands, in the order of <c>bat --help</c> and <c>bat cache --help</c>.</summary>
internal static class BatArgumentTables
{
    private static readonly string[] When = ["auto", "never", "always"];
    private static readonly string[] AutoAlwaysNever = ["auto", "always", "never"];

    /// <summary>Gets bat's own command.</summary>
    public static BatCommandDefinition Main { get; } = new(string.Empty, true,
    [
        Flag("show-all", 'A') with { ConflictsWith = ["language"] },
        Value("nonprintable-notation", "notation") with { PossibleValues = ["unicode", "caret"] },
        Value("binary", "behavior") with { PossibleValues = ["no-printing", "as-text"] },
        new BatArgumentSpec("plain", 'p', BatArgumentKind.Count) { Overrides = ["number", "number-nonblank"] },
        Value("language", "language", 'l'),
        Value("fallback-syntax", "fallback-syntax") with { Aliases = ["fallback-language"] },
        Append("highlight-line", "N:M", 'H'),
        Append("file-name", "name") with { IsPath = true },
        Flag("diff", 'd') with { ConflictsWith = ["line-range"] },
        Value("diff-context", "N") with { Validate = BatValueChecks.CheckNumber },
        Value("tabs", "T") with { Validate = BatValueChecks.CheckNumber },
        Value("wrap", "mode") with { PossibleValues = ["auto", "never", "character", "word"] },
        Flag("chop-long-lines", 'S'),
        Value("terminal-width", "width") with { Validate = BatValueChecks.CheckTerminalWidth, AllowHyphenValues = true },
        Flag("number", 'n'),
        Flag("number-nonblank", 'b'),
        Value("color", "when") with { PossibleValues = When },
        Value("italic-text", "when") with { PossibleValues = ["always", "never"] },
        Value("decorations", "when") with { PossibleValues = When },
        Flag("force-colorization", 'f') with { ConflictsWith = ["color", "decorations"] },
        Value("paging", "when") with { PossibleValues = When },
        Flag("no-paging", 'P') with { Hidden = true, HiddenAliases = ["no-pager"], Overrides = ["paging"] },
        Value("pager", "command"),
        Append("map-syntax", "glob:syntax", 'm'),
        Append("ignored-suffix", "ignored-suffix"),
        Value("theme", "theme"),
        Value("theme-light", "theme"),
        Value("theme-dark", "theme"),
        Single("list-themes") with { ConflictsWith = ["list-languages", "config-file"] },
        Flag("squeeze-blank", 's'),
        Value("squeeze-limit", "squeeze-limit") with { Validate = BatValueChecks.CheckSqueezeLimit },
        Value("strip-ansi", "when") with { PossibleValues = AutoAlwaysNever },
        Value("sanitize", "when") with { PossibleValues = AutoAlwaysNever },
        Append("style", "components") with { Validate = BatValueChecks.CheckStyle },
        Append("line-range", "N:M", 'r'),
        Single("list-languages", 'L') with { ConflictsWith = ["config-file"] },
        Flag("unbuffered", 'u'),
        Value("completion", "SHELL") with { PossibleValues = ["bash", "fish", "ps1", "zsh"], Hidden = true, Repeatable = false },
        Single("diagnostic"),
        Flag("quiet-empty", 'E'),
        Single("acknowledgements"),
        Flag("set-terminal-title"),
        Single("help", 'h'),
        Single("version", 'V') with { EndsParse = true },
        Single("config-file") with { Hidden = true },
        Single("config-dir") with { Hidden = true },
        Single("cache-dir") with { Hidden = true },
        Single("generate-config-file") with { Hidden = true },
        Single("no-config") with { Hidden = true },
        Flag("no-custom-assets") with { Hidden = true },
    ]);

    /// <summary>Gets the cache subcommand.</summary>
    public static BatCommandDefinition Cache { get; } = new("cache ", false,
    [
        Single("help", 'h') with { EndsParse = true },
        Single("build", 'b') with { ConflictsWith = ["clear"] },
        Single("clear", 'c'),
        Value("source", "dir") with { Repeatable = false, Requires = "build" },
        Value("target", "dir") with { Repeatable = false, Requires = "build" },
        Single("blank") with { Requires = "build" },
        Single("acknowledgements") with { Requires = "build" },
    ]);

    private static BatArgumentSpec Flag(string name, char? shortName = null) => new(name, shortName, BatArgumentKind.Flag);

    private static BatArgumentSpec Single(string name, char? shortName = null) => Flag(name, shortName) with { Repeatable = false };

    private static BatArgumentSpec Value(string name, string valueName, char? shortName = null) =>
        new(name, shortName, BatArgumentKind.Value) { ValueName = valueName };

    private static BatArgumentSpec Append(string name, string valueName, char? shortName = null) =>
        new(name, shortName, BatArgumentKind.Append) { ValueName = valueName };
}
