namespace Snip.UserSettings;

/// <summary>
/// Asked before a command takes options from a configuration file or an environment variable of its upstream. It allows it, except
/// inside <see cref="StartIgnoring"/>, which a host uses when its caller is not the user and cannot see those settings (ADR-0440).
/// </summary>
public static class UserSettingsGate
{
    private static readonly string[] SettingPrefixes = ["BAT_", "EXA_", "EZA_", "FZF_", "GDU_", "MLR_", "RIPGREP_"];

    // The colour variables too, because they change what --color=always writes, COLUMNS and LINES, which lay out eza's grid and help texts,
    // and the locale variables, which change the date snip json writes for %x on macOS.
    private static readonly HashSet<string> SettingNames = new(StringComparer.Ordinal)
    {
        "BLOCKSIZE",
        "BLOCK_SIZE",
        "CLICOLOR",
        "CLICOLOR_FORCE",
        "COBRA_COMPLETION_DESCRIPTIONS",
        "COLUMNS",
        "JQ_COLORS",
        "LANG",
        "LC_ALL",
        "LC_TIME",
        "LINES",
        "LS_COLORS",
        "MLRRC",
        "NO_COLOR",
        "PAGER",
        "PYTHONIOENCODING",
    };

    // Flows into the threads and tasks a command starts, and never into another host's run in the same process.
    private static readonly AsyncLocal<bool> Current = new();

    /// <summary>Gets a value indicating whether the user's settings are ignored here. A port then reads no configuration file its caller did not name.</summary>
    public static bool IsIgnoring => Current.Value;

    /// <summary>Ignores the user's settings in this caller and what it starts, until the result is disposed.</summary>
    /// <returns>What puts back what was in force before.</returns>
    public static IDisposable StartIgnoring()
    {
        Scope scope = new(Current.Value);
        Current.Value = true;
        return scope;
    }

    /// <summary>Reads a variable of the process's environment, as <see cref="WithoutIgnoredSettings"/> does.</summary>
    /// <param name="name">The variable's name.</param>
    /// <returns>The value, or <see langword="null"/> when it is not set or is an ignored setting.</returns>
    public static string? ReadVariable(string name) => IsIgnoredSetting(name) ? null : Environment.GetEnvironmentVariable(name);

    /// <summary>Limits a reader of environment variables: a variable that sets an option of an upstream is not set while settings are ignored.</summary>
    /// <param name="readVariable">Reads any variable.</param>
    /// <returns>The limited reader, which asks at each read.</returns>
    public static Func<string, string?> WithoutIgnoredSettings(Func<string, string?> readVariable)
    {
        ArgumentNullException.ThrowIfNull(readVariable);
        return name => IsIgnoredSetting(name) ? null : readVariable(name);
    }

    private static bool IsIgnoredSetting(string name) =>
        IsIgnoring && (SettingNames.Contains(name) || Array.Exists(SettingPrefixes, prefix => name.StartsWith(prefix, StringComparison.Ordinal)));

    private sealed class Scope(bool previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
