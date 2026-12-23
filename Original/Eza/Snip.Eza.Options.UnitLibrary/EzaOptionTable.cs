namespace Snip.Eza.Options;

/// <summary>Every option eza 0.23.5 takes on one platform, in the order <c>eza --help</c> lists them, with its hidden aliases and conflicts.</summary>
/// <remarks>Measured: <c>--sort</c> takes <c>inode</c> on Linux and refuses it on Windows. eza publishes no macOS binary, so macOS follows Linux.</remarks>
internal sealed class EzaOptionTable
{
    private static readonly string[] When = ["always", "auto", "never"];
    private static readonly string[] WindowsSortShown = ["name", "Name", ".name", ".Name", "size", "ext", "Ext", "date", "age", "changed", "accessed", "created", "type", "none"];
    private static readonly string[] UnixSortShown = ["name", "Name", ".name", ".Name", "size", "ext", "Ext", "date", "age", "changed", "accessed", "created", "inode", "type", "none"];
    private static readonly string[] SortHidden = ["modified", "mod", "newest", "new", "oldest", "old", "extension", "Extension", "filename", "Filename", "time", "acc", "cr", "ch"];
    private static readonly string[] TimeShown = ["modified", "changed", "accessed", "created"];
    private static readonly string[] TimeHidden = ["mod", "ch", "acc", "cr"];
    private static readonly string[] CodeModes = ["lines", "percent", "both"];

    private static readonly Dictionary<string, string> HiddenAliases = new(StringComparer.Ordinal)
    {
        ["colour"] = "color",
        ["list-dirs"] = "treat-dirs-as-files",
    };

    private static readonly (string First, string Second)[] Conflicts =
    [
        ("treat-dirs-as-files", "recurse"),
        ("treat-dirs-as-files", "tree"),
        ("time", "modified"),
        ("time", "accessed"),
        ("time", "changed"),
        ("time", "created"),
    ];

    private static readonly EzaOptionTable Windows = new(WindowsSortShown);
    private static readonly EzaOptionTable Unix = new(UnixSortShown);

    private EzaOptionTable(string[] sortShown) => Options =
    [
        Flag("stdin", null),
        new("help", '?', EzaOptionKind.Help, "", EzaValueCheck.Text, [], []),
        new("version", 'v', EzaOptionKind.Version, "", EzaValueCheck.Text, [], []),
        Flag("oneline", '1'),
        Flag("long", 'l'),
        Flag("grid", 'G'),
        Flag("across", 'x'),
        Flag("recurse", 'R'),
        Flag("tree", 'T'),
        Number("level", 'L', "DEPTH"),
        Choice("code", null, EzaOptionKind.EqualsValue, "MODE", CodeModes),
        Flag("follow-symlinks", null),
        Number("width", 'w', "COLS"),
        Choice("classify", 'F', EzaOptionKind.OptionalValue, "WHEN", When),
        Flag("dereference", 'X'),
        Choice("absolute", null, EzaOptionKind.OptionalValue, "absolute", ["on", "off", "follow"]),
        Choice("color", null, EzaOptionKind.OptionalValue, "WHEN", When),
        Choice("color-scale", null, EzaOptionKind.MultiValue, "FIELDS", ["all", "age", "size"]),
        Choice("color-scale-mode", null, EzaOptionKind.Value, "MODE", ["fixed", "gradient"]),
        Choice("icons", null, EzaOptionKind.OptionalValue, "WHEN", When),
        Choice("hyperlink", null, EzaOptionKind.OptionalValue, "WHEN", When),
        Flag("no-quotes", null),
        Flag("short-nix", null),
        new("all", 'a', EzaOptionKind.Count, "", EzaValueCheck.Text, [], []),
        Flag("almost-all", 'A'),
        Flag("treat-dirs-as-files", 'd'),
        Flag("only-dirs", 'D'),
        Flag("only-files", 'f'),
        Flag("show-symlinks", null),
        Flag("no-symlinks", null),
        new("ignore-glob", 'I', EzaOptionKind.Value, "GLOBS", EzaValueCheck.Text, [], []),
        Flag("git-ignore", null),
        Flag("group-directories-first", null),
        Flag("group-directories-last", null),
        new("sort", 's', EzaOptionKind.Value, "FIELD", EzaValueCheck.Choice, sortShown, [.. sortShown, .. SortHidden]),
        Flag("reverse", 'r'),
        Flag("header", 'h'),
        Flag("inode", 'i'),
        Choice("loc", null, EzaOptionKind.EqualsValue, "MODE", CodeModes),
        Flag("octal-permissions", 'o'),
        Flag("links", 'H'),
        Flag("binary", 'b'),
        Flag("bytes", 'B'),
        Flag("total-size", null),
        Flag("blocksize", 'S'),
        Flag("group", 'g'),
        Flag("smart-group", null),
        Flag("numeric", 'n'),
        new("time", 't', EzaOptionKind.Value, "FIELD", EzaValueCheck.Choice, TimeShown, [.. TimeShown, .. TimeHidden]),
        Flag("modified", 'm'),
        Flag("accessed", 'u'),
        Flag("changed", null),
        Flag("created", 'U'),
        new("time-style", null, EzaOptionKind.Value, "STYLE", EzaValueCheck.TimeStyle, [], []),
        Flag("flags", 'O'),
        Flag("context", 'Z'),
        Flag("git", null),
        Flag("git-repos", null),
        Flag("git-repos-no-status", null),
        Flag("mounts", 'M'),
        Flag("extended", '@'),
        Flag("no-permissions", null),
        Flag("no-filesize", null),
        Flag("no-user", null),
        Flag("no-time", null),
        Flag("no-git", null),
    ];

    /// <summary>Every option, in the order <c>eza --help</c> lists them.</summary>
    public IReadOnlyList<EzaOptionSpec> Options { get; }

    /// <summary>Returns the options of eza's Windows build or of its Linux and macOS build.</summary>
    /// <param name="windowsRules">True for the Windows build, false for the Linux and macOS build.</param>
    /// <returns>The options.</returns>
    public static EzaOptionTable For(bool windowsRules) => windowsRules ? Windows : Unix;

    /// <summary>Finds an option by its long name or hidden alias.</summary>
    /// <param name="name">The long name without its dashes.</param>
    /// <returns>The option, or <see langword="null"/> when eza has none of that name.</returns>
    public EzaOptionSpec? FindLong(string name)
    {
        string canonical = HiddenAliases.GetValueOrDefault(name, name);
        return Options.FirstOrDefault(spec => spec.Long == canonical);
    }

    /// <summary>Finds an option by its short name.</summary>
    /// <param name="name">The short name.</param>
    /// <returns>The option, or <see langword="null"/> when eza has none of that name.</returns>
    public EzaOptionSpec? FindShort(char name) => Options.FirstOrDefault(spec => spec.Short == name);

    /// <summary>Whether eza refuses the two options together.</summary>
    /// <param name="first">One option.</param>
    /// <param name="second">The other option.</param>
    /// <returns><see langword="true"/> when they conflict, in either order.</returns>
    public static bool Conflict(EzaOptionSpec first, EzaOptionSpec second) =>
        Conflicts.Contains((first.Long, second.Long)) || Conflicts.Contains((second.Long, first.Long));

    private static EzaOptionSpec Flag(string name, char? shortName) =>
        new(name, shortName, EzaOptionKind.Flag, "", EzaValueCheck.Text, [], []);

    private static EzaOptionSpec Number(string name, char shortName, string placeholder) =>
        new(name, shortName, EzaOptionKind.Value, placeholder, EzaValueCheck.Unsigned, [], []);

    private static EzaOptionSpec Choice(string name, char? shortName, EzaOptionKind kind, string placeholder, string[] values) =>
        new(name, shortName, kind, placeholder, EzaValueCheck.Choice, values, values);
}
