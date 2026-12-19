namespace Snip.Gdu.Options;

/// <summary>
/// gdu's <c>initConfig</c>: reads the system config file (not on Windows), then the user's
/// (<c>--config-file</c>, else <c>~/.config/gdu/gdu.yaml</c> when it exists, else
/// <c>~/.gdu.yaml</c>) into the options, and collects the lines gdu prints about them on stderr.
/// A file that does not parse changes nothing; unknown keys are applied around and warned of.
/// </summary>
internal sealed class GduConfigLoader(IGduConfigFileSystem files)
{
    private readonly List<string> errors = [];
    private readonly List<string> warnings = [];

    /// <summary>
    /// Loads the config files for the command line <paramref name="arguments"/>; returns the
    /// options they set and, in <paramref name="messages"/>, the stderr lines gdu prints for them.
    /// </summary>
    public GduOptions Load(IReadOnlyList<string> arguments, out IReadOnlyList<string> messages)
    {
        GduOptions options = new();
        if (files.SystemConfigPath is string systemPath)
        {
            options = LoadFile(systemPath, options, explicitPath: false);
        }

        string? userPath = ExplicitConfigFile(arguments) ?? DefaultConfigFile();
        if (userPath is not null)
        {
            options = LoadFile(userPath, options with { ConfigFile = userPath }, ExplicitConfigFile(arguments) is not null);
        }

        messages = [.. errors.Select(error => $"gdu: ignoring the config file: {error}"), .. warnings.Select(warning => $"gdu: {warning}")];
        return options;
    }

    /// <summary>gdu's <c>setConfigFilePath</c>: the first <c>--config-file=x</c> or <c>--config-file x</c> anywhere.</summary>
    private static string? ExplicitConfigFile(IReadOnlyList<string> arguments)
    {
        for (int index = 0; index < arguments.Count; index++)
        {
            if (arguments[index].StartsWith("--config-file=", StringComparison.Ordinal))
            {
                return arguments[index]["--config-file=".Length..];
            }

            if (arguments[index] == "--config-file" && index + 1 < arguments.Count)
            {
                return arguments[index + 1];
            }
        }

        return null;
    }

    private string? DefaultConfigFile()
    {
        string? home = files.HomeDirectory(out string? error);
        if (home is null)
        {
            errors.Add(error ?? "");
            return null;
        }

        string configured = Path.Join(home, ".config", "gdu", "gdu.yaml");
        return files.FileExists(configured) ? configured : Path.Join(home, ".gdu.yaml");
    }

    private GduOptions LoadFile(string path, GduOptions options, bool explicitPath)
    {
        GduConfigFileRead read = files.ReadFile(path);
        if (read.Text is null)
        {
            if (explicitPath || !read.NotFound)
            {
                errors.Add($"{path}: {read.Error}");
            }

            return options;
        }

        GduConfigApplier applier = new(options);
        string? error = applier.Apply(read.Text);
        if (error is not null)
        {
            errors.Add($"{path}: {error}");
            return options;
        }

        if (applier.UnknownKeys.Count > 0)
        {
            warnings.Add($"{path}: ignoring unknown settings: {string.Join(", ", applier.UnknownKeys)}");
        }

        return applier.Options;
    }
}
