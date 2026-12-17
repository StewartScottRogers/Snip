using System.Globalization;

namespace Snip.Eza.Options;

/// <summary>
/// Every option eza 0.23.5's command line gave. A switch is <see langword="true"/> when given; a value option holds its
/// last occurrence's value as given (hidden aliases such as <c>--sort=mod</c> kept as written), an empty string when an
/// optional value was left out, or <see langword="null"/> when the option was not given.
/// </summary>
public sealed record EzaOptions
{
    private readonly EzaParsedArguments _parsed;

    internal EzaOptions(EzaParsedArguments parsed, EzaEnvironment environment)
    {
        _parsed = parsed;
        Environment = environment;
    }

    /// <summary>The environment variables eza reads.</summary>
    public EzaEnvironment Environment { get; }

    /// <summary>The FILE arguments, in order.</summary>
    public IReadOnlyList<string> Files => _parsed.Files;

    /// <summary><c>-a</c>/<c>--all</c>: how often it was given (twice also lists <c>.</c> and <c>..</c>).</summary>
    public int All => _parsed.CountOf("all");

    /// <summary><c>-L</c>/<c>--level</c>: the recursion depth limit.</summary>
    public ulong? Level => NumberOf("level");

    /// <summary><c>-w</c>/<c>--width</c>: the screen width in columns.</summary>
    public ulong? Width => NumberOf("width");

    /// <summary><c>--color-scale</c>: the fields to highlight, empty when given without one.</summary>
    public IReadOnlyList<string>? ColorScale => _parsed.IsGiven("color-scale") ? _parsed.ValuesOf("color-scale") : null;

    private bool On(string name) => _parsed.IsGiven(name);

    private ulong? NumberOf(string name)
    {
        string? value = _parsed.ValueOf(name);
        return value is null ? null : ulong.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }

    /// <summary><c>--stdin</c>.</summary>
    public bool Stdin => On("stdin");

    /// <summary><c>-?/--help</c>.</summary>
    public bool Help => On("help");

    /// <summary><c>-v/--version</c>.</summary>
    public bool Version => On("version");

    /// <summary><c>-1/--oneline</c>.</summary>
    public bool OneLine => On("oneline");

    /// <summary><c>-l/--long</c>.</summary>
    public bool Long => On("long");

    /// <summary><c>-G/--grid</c>.</summary>
    public bool Grid => On("grid");

    /// <summary><c>-x/--across</c>.</summary>
    public bool Across => On("across");

    /// <summary><c>-R/--recurse</c>.</summary>
    public bool Recurse => On("recurse");

    /// <summary><c>-T/--tree</c>.</summary>
    public bool Tree => On("tree");

    /// <summary><c>--code[=MODE]</c>: its value.</summary>
    public string? Code => _parsed.ValueOf("code");

    /// <summary><c>--follow-symlinks</c>.</summary>
    public bool FollowSymlinks => On("follow-symlinks");

    /// <summary><c>-F/--classify [WHEN]</c>: its value.</summary>
    public string? Classify => _parsed.ValueOf("classify");

    /// <summary><c>-X/--dereference</c>.</summary>
    public bool Dereference => On("dereference");

    /// <summary><c>--absolute [on|off|follow]</c>: its value.</summary>
    public string? Absolute => _parsed.ValueOf("absolute");

    /// <summary><c>--color [WHEN]</c>: its value.</summary>
    public string? Color => _parsed.ValueOf("color");

    /// <summary><c>--color-scale-mode MODE</c>: its value.</summary>
    public string? ColorScaleMode => _parsed.ValueOf("color-scale-mode");

    /// <summary><c>--icons [WHEN]</c>: its value.</summary>
    public string? Icons => _parsed.ValueOf("icons");

    /// <summary><c>--hyperlink [WHEN]</c>: its value.</summary>
    public string? Hyperlink => _parsed.ValueOf("hyperlink");

    /// <summary><c>--no-quotes</c>.</summary>
    public bool NoQuotes => On("no-quotes");

    /// <summary><c>--short-nix</c>.</summary>
    public bool ShortNix => On("short-nix");

    /// <summary><c>-A/--almost-all</c>.</summary>
    public bool AlmostAll => On("almost-all");

    /// <summary><c>-d/--treat-dirs-as-files</c>.</summary>
    public bool TreatDirsAsFiles => On("treat-dirs-as-files");

    /// <summary><c>-D/--only-dirs</c>.</summary>
    public bool OnlyDirs => On("only-dirs");

    /// <summary><c>-f/--only-files</c>.</summary>
    public bool OnlyFiles => On("only-files");

    /// <summary><c>--show-symlinks</c>.</summary>
    public bool ShowSymlinks => On("show-symlinks");

    /// <summary><c>--no-symlinks</c>.</summary>
    public bool NoSymlinks => On("no-symlinks");

    /// <summary><c>-I/--ignore-glob GLOBS</c>: its value.</summary>
    public string? IgnoreGlob => _parsed.ValueOf("ignore-glob");

    /// <summary><c>--git-ignore</c>.</summary>
    public bool GitIgnore => On("git-ignore");

    /// <summary><c>--group-directories-first</c>.</summary>
    public bool GroupDirectoriesFirst => On("group-directories-first");

    /// <summary><c>--group-directories-last</c>.</summary>
    public bool GroupDirectoriesLast => On("group-directories-last");

    /// <summary><c>-s/--sort FIELD</c>: its value.</summary>
    public string? Sort => _parsed.ValueOf("sort");

    /// <summary><c>-r/--reverse</c>.</summary>
    public bool Reverse => On("reverse");

    /// <summary><c>-h/--header</c>.</summary>
    public bool Header => On("header");

    /// <summary><c>-i/--inode</c>.</summary>
    public bool Inode => On("inode");

    /// <summary><c>--loc[=MODE]</c>: its value.</summary>
    public string? Loc => _parsed.ValueOf("loc");

    /// <summary><c>-o/--octal-permissions</c>.</summary>
    public bool OctalPermissions => On("octal-permissions");

    /// <summary><c>-H/--links</c>.</summary>
    public bool Links => On("links");

    /// <summary><c>-b/--binary</c>.</summary>
    public bool Binary => On("binary");

    /// <summary><c>-B/--bytes</c>.</summary>
    public bool Bytes => On("bytes");

    /// <summary><c>--total-size</c>.</summary>
    public bool TotalSize => On("total-size");

    /// <summary><c>-S/--blocksize</c>.</summary>
    public bool Blocksize => On("blocksize");

    /// <summary><c>-g/--group</c>.</summary>
    public bool Group => On("group");

    /// <summary><c>--smart-group</c>.</summary>
    public bool SmartGroup => On("smart-group");

    /// <summary><c>-n/--numeric</c>.</summary>
    public bool Numeric => On("numeric");

    /// <summary><c>-t/--time FIELD</c>: its value.</summary>
    public string? Time => _parsed.ValueOf("time");

    /// <summary><c>-m/--modified</c>.</summary>
    public bool Modified => On("modified");

    /// <summary><c>-u/--accessed</c>.</summary>
    public bool Accessed => On("accessed");

    /// <summary><c>--changed</c>.</summary>
    public bool Changed => On("changed");

    /// <summary><c>-U/--created</c>.</summary>
    public bool Created => On("created");

    /// <summary><c>--time-style STYLE</c>: its value.</summary>
    public string? TimeStyle => _parsed.ValueOf("time-style");

    /// <summary><c>-O/--flags</c>.</summary>
    public bool Flags => On("flags");

    /// <summary><c>-Z/--context</c>.</summary>
    public bool Context => On("context");

    /// <summary><c>--git</c>.</summary>
    public bool Git => On("git");

    /// <summary><c>--git-repos</c>.</summary>
    public bool GitRepos => On("git-repos");

    /// <summary><c>--git-repos-no-status</c>.</summary>
    public bool GitReposNoStatus => On("git-repos-no-status");

    /// <summary><c>-M/--mounts</c>.</summary>
    public bool Mounts => On("mounts");

    /// <summary><c>-@/--extended</c>.</summary>
    public bool Extended => On("extended");

    /// <summary><c>--no-permissions</c>.</summary>
    public bool NoPermissions => On("no-permissions");

    /// <summary><c>--no-filesize</c>.</summary>
    public bool NoFilesize => On("no-filesize");

    /// <summary><c>--no-user</c>.</summary>
    public bool NoUser => On("no-user");

    /// <summary><c>--no-time</c>.</summary>
    public bool NoTime => On("no-time");

    /// <summary><c>--no-git</c>.</summary>
    public bool NoGit => On("no-git");
}
