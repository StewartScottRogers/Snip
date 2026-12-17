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
        try
        {
            RipgrepSettings settings = RipgrepArgumentApplier.Apply(RipgrepSettings.Defaults, arguments);
            if (!settings.NoConfig && !string.IsNullOrEmpty(configPath))
            {
                settings = ApplyWithConfig(settings, arguments, configPath, configFileReader, messages);
            }

            return new RipgrepParseResult(ResolvePattern(settings), messages, null);
        }
        catch (RipgrepCommandLineException exception)
        {
            return new RipgrepParseResult(null, messages, "rg: " + exception.Message);
        }
    }

    private static RipgrepSettings ApplyWithConfig(RipgrepSettings commandLineOnly, IReadOnlyList<string> arguments, string configPath, IRipgrepConfigFileReader configFileReader, List<string> messages)
    {
        if (!configFileReader.TryReadAllText(configPath, out string contents, out string errorText))
        {
            messages.Add($"rg: failed to read the file specified in RIPGREP_CONFIG_PATH: {configPath}: {errorText}");
            return commandLineOnly;
        }

        IEnumerable<string> configArguments = contents.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'));
        return RipgrepArgumentApplier.Apply(RipgrepSettings.Defaults, [.. configArguments, .. arguments]);
    }

    private static RipgrepSettings ResolvePattern(RipgrepSettings settings)
    {
        if (settings.PatternSources.Count > 0 || settings.RunMode != RipgrepRunMode.Search || settings.SpecialMode != RipgrepSpecialMode.None)
        {
            return settings;
        }

        RipgrepPathSource first = settings.PathSources.FirstOrDefault(source => source.Kind == RipgrepPathSourceKind.Path)
            ?? throw new RipgrepCommandLineException("ripgrep requires at least one pattern to execute a search");
        return settings with { Pattern = first.Value, PathSources = [.. settings.PathSources.Where(source => !ReferenceEquals(source, first))] };
    }
}
