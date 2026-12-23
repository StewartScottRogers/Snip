namespace Snip.Bat.Options;

/// <summary>Turns the arguments a clap parse found into typed <see cref="BatOptions"/> and <see cref="BatCacheOptions"/>.</summary>
internal static class BatOptionsBuilder
{
    private static readonly Dictionary<string, Action<BatOptions, BatArgumentOccurrence>> MainSetters = new()
    {
        ["show-all"] = (options, _) => options.ShowAll = true,
        ["nonprintable-notation"] = (options, given) => options.NonprintableNotation = Last(given) == "caret" ? BatNonprintableNotation.Caret : BatNonprintableNotation.Unicode,
        ["binary"] = (options, given) => options.Binary = Last(given) == "as-text" ? BatBinaryBehavior.AsText : BatBinaryBehavior.NoPrinting,
        ["plain"] = (options, given) => options.PlainCount = given.Count,
        ["language"] = (options, given) => options.Language = Last(given),
        ["fallback-syntax"] = (options, given) => options.FallbackSyntax = Last(given),
        ["highlight-line"] = (options, given) => AddAll(options.HighlightLines, given),
        ["file-name"] = (options, given) => AddAll(options.FileNames, given),
        ["diff"] = (options, _) => options.Diff = true,
        ["diff-context"] = (options, given) => options.DiffContext = Unsigned(given),
        ["tabs"] = (options, given) => options.Tabs = Unsigned(given),
        ["wrap"] = (options, given) => options.Wrap = Wrap(Last(given)),
        ["chop-long-lines"] = (options, _) => options.ChopLongLines = true,
        ["terminal-width"] = (options, given) => options.TerminalWidth = TerminalWidth(given),
        ["number"] = (options, _) => options.Number = true,
        ["number-nonblank"] = (options, _) => options.NumberNonblank = true,
        ["color"] = (options, given) => options.Color = When(Last(given)),
        ["italic-text"] = (options, given) => options.ItalicText = Last(given) == "always",
        ["decorations"] = (options, given) => options.Decorations = When(Last(given)),
        ["force-colorization"] = (options, _) => options.ForceColorization = true,
        ["paging"] = (options, given) => options.Paging = When(Last(given)),
        ["no-paging"] = (options, _) => options.NoPaging = true,
        ["pager"] = (options, given) => options.Pager = Last(given),
        ["map-syntax"] = (options, given) => AddAll(options.MapSyntax, given),
        ["ignored-suffix"] = (options, given) => AddAll(options.IgnoredSuffixes, given),
        ["theme"] = (options, given) => options.Theme = Last(given),
        ["theme-light"] = (options, given) => options.ThemeLight = Last(given),
        ["theme-dark"] = (options, given) => options.ThemeDark = Last(given),
        ["list-themes"] = (options, _) => options.ListThemes = true,
        ["squeeze-blank"] = (options, _) => options.SqueezeBlank = true,
        ["squeeze-limit"] = (options, given) => options.SqueezeLimit = Unsigned(given),
        ["strip-ansi"] = (options, given) => options.StripAnsi = When(Last(given)),
        ["sanitize"] = (options, given) => options.Sanitize = When(Last(given)),
        ["style"] = (options, given) => AddAll(options.Styles, given),
        ["line-range"] = (options, given) => AddAll(options.LineRanges, given),
        ["list-languages"] = (options, _) => options.ListLanguages = true,
        ["unbuffered"] = (options, _) => options.Unbuffered = true,
        ["completion"] = (options, given) => options.Completion = Shell(Last(given)),
        ["diagnostic"] = (options, _) => options.Diagnostic = true,
        ["quiet-empty"] = (options, _) => options.QuietEmpty = true,
        ["acknowledgements"] = (options, _) => options.Acknowledgements = true,
        ["set-terminal-title"] = (options, _) => options.SetTerminalTitle = true,
        ["help"] = (options, given) => (options.Help, options.ShortHelp) = (true, given.LastGivenShort),
        ["version"] = (options, _) => options.Version = true,
        ["config-file"] = (options, _) => options.ConfigFile = true,
        ["config-dir"] = (options, _) => options.ConfigDir = true,
        ["cache-dir"] = (options, _) => options.CacheDir = true,
        ["generate-config-file"] = (options, _) => options.GenerateConfigFile = true,
        ["no-config"] = (options, _) => options.NoConfig = true,
        ["no-custom-assets"] = (options, _) => options.NoCustomAssets = true,
    };

    private static readonly Dictionary<string, Action<BatCacheOptions, BatArgumentOccurrence>> CacheSetters = new()
    {
        ["help"] = (options, given) => (options.Help, options.ShortHelp) = (true, given.LastGivenShort),
        ["build"] = (options, _) => options.Build = true,
        ["clear"] = (options, _) => options.Clear = true,
        ["source"] = (options, given) => options.Source = Last(given),
        ["target"] = (options, given) => options.Target = Last(given),
        ["blank"] = (options, _) => options.Blank = true,
        ["acknowledgements"] = (options, _) => options.Acknowledgements = true,
    };

    /// <summary>Builds bat's options.</summary>
    /// <param name="matches">What the parse found.</param>
    /// <returns>The options.</returns>
    public static BatOptions BuildOptions(BatArgumentMatches matches)
    {
        BatOptions options = new();
        foreach (BatArgumentOccurrence occurrence in matches.Arguments)
        {
            MainSetters[occurrence.Spec.Long](options, occurrence);
        }

        options.PlainGivenAfterPaging = LastPosition(matches, "plain") > LastPosition(matches, "paging");
        AddAll(options.Files, matches.Files);
        return options;
    }

    /// <summary>Builds the cache subcommand's options.</summary>
    /// <param name="matches">What the parse found.</param>
    /// <returns>The options.</returns>
    public static BatCacheOptions BuildCacheOptions(BatArgumentMatches matches)
    {
        BatCacheOptions options = new();
        foreach (BatArgumentOccurrence occurrence in matches.Arguments)
        {
            CacheSetters[occurrence.Spec.Long](options, occurrence);
        }

        return options;
    }

    private static int LastPosition(BatArgumentMatches matches, string name) =>
        matches.Arguments.Find(occurrence => occurrence.Spec.Long == name)?.LastPosition ?? 0;

    private static string Last(BatArgumentOccurrence given) => given.Values[^1];

    private static void AddAll(IList<string> target, IEnumerable<string> values)
    {
        foreach (string value in values)
        {
            target.Add(value);
        }
    }

    private static void AddAll(IList<string> target, BatArgumentOccurrence given) => AddAll(target, given.Values);

    private static ulong Unsigned(BatArgumentOccurrence given)
    {
        _ = BatValueChecks.TryParseUnsigned(Last(given), out ulong value);
        return value;
    }

    private static BatTerminalWidth TerminalWidth(BatArgumentOccurrence given)
    {
        _ = BatValueChecks.TryParseTerminalWidth(Last(given), out BatTerminalWidth width);
        return width;
    }

    private static BatWhen When(string value) => value switch
    {
        "auto" => BatWhen.Auto,
        "never" => BatWhen.Never,
        _ => BatWhen.Always,
    };

    private static BatWrapMode Wrap(string value) => value switch
    {
        "auto" => BatWrapMode.Auto,
        "never" => BatWrapMode.Never,
        "character" => BatWrapMode.Character,
        _ => BatWrapMode.Word,
    };

    private static BatCompletionShell Shell(string value) => value switch
    {
        "bash" => BatCompletionShell.Bash,
        "fish" => BatCompletionShell.Fish,
        "ps1" => BatCompletionShell.PowerShell,
        _ => BatCompletionShell.Zsh,
    };
}
