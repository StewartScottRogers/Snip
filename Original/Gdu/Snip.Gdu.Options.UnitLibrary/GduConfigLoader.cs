using Snip.UserSettings;

namespace Snip.Gdu.Options;

/// <summary>
/// gdu's <c>initConfig</c>: reads the system config file (not on Windows), then the user's
/// (<c>--config-file</c>, else <c>~/.config/gdu/gdu.yaml</c> when it exists, else
/// <c>~/.gdu.yaml</c>) into the options, and collects what gdu tells about them on stderr and in its log.
/// A file that does not parse changes nothing; unknown keys are applied around and warned of.
/// Where the user's settings are ignored, only the file of <c>--config-file</c> is read (ADR-0440).
/// </summary>
internal sealed class GduConfigLoader(IGduConfigFileSystem files)
{
    private readonly List<IReadOnlyList<string>> errors = [];
    private readonly List<string> warnings = [];

    /// <summary>Loads the config files for the command line <paramref name="arguments"/>.</summary>
    public GduConfigLoad Load(IReadOnlyList<string> arguments)
    {
        GduOptions baseline = new();
        if (!UserSettingsGate.IsIgnoring && files.SystemConfigPath is string systemPath)
        {
            baseline = LoadFile(systemPath, baseline, explicitPath: false, out _);
        }

        GduYamlNode? userFile = null;
        GduOptions options = baseline;
        string? explicitPath = ExplicitConfigFile(arguments);
        string? userPath = explicitPath ?? DefaultConfigFile();
        if (userPath is not null)
        {
            options = LoadFile(userPath, options with { ConfigFile = userPath }, explicitPath is not null, out userFile);
        }

        return new GduConfigLoad(options, baseline, userFile, errors, warnings);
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
        if (UserSettingsGate.IsIgnoring)
        {
            return null;
        }

        string path = GduCommandLine.FindDefaultConfigFile(files, out string? error);
        if (error is null)
        {
            return path;
        }

        errors.Add([error]);
        return null;
    }

    private GduOptions LoadFile(string path, GduOptions options, bool explicitPath, out GduYamlNode? document)
    {
        document = null;
        GduConfigFileRead read = files.ReadFile(path);
        if (read.Text is null)
        {
            if (explicitPath || !read.NotFound)
            {
                errors.Add([$"{path}: {read.Error}"]);
            }

            return options;
        }

        GduConfigApplier applier = new(options);
        IReadOnlyList<string>? error = applier.Apply(read.Text, out GduYamlNode? root);
        if (error is not null)
        {
            errors.Add([$"{path}: {error[0]}", .. error.Skip(1)]);
            return options;
        }

        if (applier.UnknownKeys.Count > 0)
        {
            warnings.Add($"{path}: ignoring unknown settings: {string.Join(", ", applier.UnknownKeys)}");
        }

        document = root;
        return applier.Options;
    }
}
