namespace Snip.Ripgrep.Options.Flags;

/// <summary>Parses ripgrep's <c>RIPGREP_CONFIG_PATH</c> file and command line into <see cref="RipgrepSettings"/>.</summary>
public static class RipgrepCommandLineParser
{
    /// <summary>Parses the arguments after <c>rg</c>, with the config file's arguments read first unless <c>--no-config</c> is given.</summary>
    /// <param name="arguments">The command-line arguments.</param>
    /// <param name="configPath">The value of <c>RIPGREP_CONFIG_PATH</c>; <see langword="null"/> or empty for none.</param>
    /// <param name="configFileReader">The seam that reads the config file.</param>
    /// <returns>The settings, or ripgrep's error text and exit code 2.</returns>
    public static RipgrepParseResult Parse(IReadOnlyList<string> arguments, string? configPath, IRipgrepConfigFileReader configFileReader)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(configFileReader);
        List<string> messages = [];
        RipgrepConfigStage? config = null;
        try
        {
            RipgrepSettings settings = RipgrepArgumentApplier.Apply(RipgrepSettings.Defaults, arguments);
            IReadOnlyList<string>? configArguments = settings.NoConfig || string.IsNullOrEmpty(configPath) ? null : ReadConfig(configPath, configFileReader, messages);
            config = settings.SpecialMode == RipgrepSpecialMode.None ? new RipgrepConfigStage(settings.LogLevel, settings.NoConfig, configArguments) : null;
            if (configArguments is not null)
            {
                settings = RipgrepArgumentApplier.Apply(RipgrepSettings.Defaults, [.. configArguments, .. arguments]);
            }

            return ResolvePattern(settings) is RipgrepSettings resolved
                ? new RipgrepParseResult(resolved, messages, null) { Config = config }
                : new RipgrepParseResult(null, messages, "rg: ripgrep requires at least one pattern to execute a search") { Config = config, SettingsWithoutPattern = settings };
        }
        catch (RipgrepCommandLineException exception)
        {
            return new RipgrepParseResult(null, messages, "rg: " + exception.Message) { Config = config, Advice = exception.Advice };
        }
    }

    private static string[]? ReadConfig(string configPath, IRipgrepConfigFileReader configFileReader, List<string> messages)
    {
        if (!configFileReader.TryReadAllText(configPath, out string contents, out string errorText))
        {
            messages.Add($"rg: failed to read the file specified in RIPGREP_CONFIG_PATH: {configPath}: {errorText}");
            return null;
        }

        return [.. contents.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#'))];
    }

    // Null when there is no pattern.
    private static RipgrepSettings? ResolvePattern(RipgrepSettings settings)
    {
        if (settings.PatternSources.Count > 0 || settings.RunMode != RipgrepRunMode.Search || settings.SpecialMode != RipgrepSpecialMode.None)
        {
            return settings;
        }

        RipgrepPathSource? first = settings.PathSources.FirstOrDefault(source => source.Kind == RipgrepPathSourceKind.Path);
        return first is null ? null : settings with { Pattern = first.Value, PathSources = [.. settings.PathSources.Where(source => !ReferenceEquals(source, first))] };
    }
}
