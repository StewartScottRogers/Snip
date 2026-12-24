using static Snip.Ripgrep.Options.Flags.RipgrepFlag;

namespace Snip.Ripgrep.Options.Flags;

/// <summary>ripgrep's Output modes, Logging and Other behaviours flags, as <c>rg --help</c> groups them, with their negations.</summary>
internal static class RipgrepModeFlags
{
    private static readonly Dictionary<string, RipgrepGenerateKind> GenerateChoices = new(StringComparer.Ordinal)
    {
        ["man"] = RipgrepGenerateKind.Man,
        ["complete-bash"] = RipgrepGenerateKind.CompleteBash,
        ["complete-zsh"] = RipgrepGenerateKind.CompleteZsh,
        ["complete-fish"] = RipgrepGenerateKind.CompleteFish,
        ["complete-powershell"] = RipgrepGenerateKind.CompletePowerShell,
        ["complete-nushell"] = RipgrepGenerateKind.CompleteNushell,
    };

    /// <summary>The flags.</summary>
    public static IReadOnlyList<RipgrepFlag> All { get; } =
    [
        Switch("count", 'c', s => s with { SearchMode = RipgrepSearchMode.Count }),
        Switch("count-matches", null, s => s with { SearchMode = RipgrepSearchMode.CountMatches }),
        Switch("files-with-matches", 'l', s => s with { SearchMode = RipgrepSearchMode.FilesWithMatches }),
        Switch("files-without-match", null, s => s with { SearchMode = RipgrepSearchMode.FilesWithoutMatch }),
        Switch("json", null, s => s with { SearchMode = RipgrepSearchMode.Json }),
        Switch("no-json", null, s => s.SearchMode == RipgrepSearchMode.Json ? s with { SearchMode = RipgrepSearchMode.Standard } : s),
        Switch("debug", null, s => s with { LogLevel = RipgrepLogLevel.Debug }),
        Switch("trace", null, s => s with { LogLevel = RipgrepLogLevel.Trace }),
        Switch("no-ignore-messages", null, s => s with { NoIgnoreMessages = true }),
        Switch("ignore-messages", null, s => s with { NoIgnoreMessages = false }),
        Switch("no-messages", null, s => s with { NoMessages = true }),
        Switch("messages", null, s => s with { NoMessages = false }),
        Switch("stats", null, s => s with { Stats = true }),
        Switch("no-stats", null, s => s with { Stats = false }),
        Switch("files", null, s => s with { RunMode = RipgrepRunMode.Files }),
        Valued("generate", null, (s, v) => s with { RunMode = RipgrepRunMode.Generate, GenerateKind = RipgrepValueParsers.Choice(v, GenerateChoices) }),
        Switch("no-config", null, s => s with { NoConfig = true }),
        Switch("type-list", null, s => s with { RunMode = RipgrepRunMode.TypeList }),
        Switch("pcre2-version", null, s => s with { SpecialMode = RipgrepSpecialMode.Pcre2Version }),
        Switch("version", null, s => s with { SpecialMode = RipgrepSpecialMode.LongVersion }),
        Switch("help", null, s => s with { SpecialMode = RipgrepSpecialMode.LongHelp }),
        Switch(null, 'h', s => s with { SpecialMode = RipgrepSpecialMode.ShortHelp }),
        Switch(null, 'V', s => s with { SpecialMode = RipgrepSpecialMode.ShortVersion }),
    ];
}
