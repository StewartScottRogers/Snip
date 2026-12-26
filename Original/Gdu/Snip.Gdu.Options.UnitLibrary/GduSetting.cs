namespace Snip.Gdu.Options;

/// <summary>
/// One gdu setting: its flag (long name and shorthand, if any), its config file key (if any), its
/// Go type, and how a value lands in <see cref="GduOptions"/>.
/// </summary>
/// <param name="FlagName">The long flag name without dashes, or null for a config-only key.</param>
/// <param name="Shorthand">The one-letter shorthand, or <c>'\0'</c> for none.</param>
/// <param name="ConfigKey">The config file key, dotted for a nested one, or null when the file cannot set it.</param>
/// <param name="Kind">The Go type of the value.</param>
/// <param name="Apply">Returns the options with this setting set to the value.</param>
/// <param name="ReadList">For a list setting, returns its current list, which a repeated flag appends to.</param>
internal sealed record GduSetting(
    string? FlagName,
    char Shorthand,
    string? ConfigKey,
    GduSettingKind Kind,
    Func<GduOptions, GduSettingValue, GduOptions> Apply,
    Func<GduOptions, IReadOnlyList<string>>? ReadList = null)
{
    /// <summary>The flag as pflag names it in an error: <c>-t, --top</c>, or <c>--depth</c>.</summary>
    public string DisplayName => Shorthand == '\0' ? $"--{FlagName}" : $"-{Shorthand}, --{FlagName}";

    /// <summary>A bool setting.</summary>
    public static GduSetting Bool(string? flag, char shorthand, string? key, Func<GduOptions, bool, GduOptions> set) =>
        new(flag, shorthand, key, GduSettingKind.Bool, (options, value) => set(options, value.Bool));

    /// <summary>An integer setting.</summary>
    public static GduSetting Int(string flag, char shorthand, string key, Func<GduOptions, long, GduOptions> set) =>
        new(flag, shorthand, key, GduSettingKind.Int, (options, value) => set(options, value.Int));

    /// <summary>A string setting.</summary>
    public static GduSetting String(string? flag, char shorthand, string? key, Func<GduOptions, string, GduOptions> set) =>
        new(flag, shorthand, key, GduSettingKind.String, (options, value) => set(options, value.Text));

    /// <summary>A string list setting.</summary>
    public static GduSetting List(
        string flag,
        char shorthand,
        string key,
        Func<GduOptions, IReadOnlyList<string>> read,
        Func<GduOptions, IReadOnlyList<string>, GduOptions> set) =>
        new(flag, shorthand, key, GduSettingKind.StringList, (options, value) => set(options, value.List), read);
}
