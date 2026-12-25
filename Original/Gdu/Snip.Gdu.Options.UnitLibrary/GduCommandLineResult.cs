namespace Snip.Gdu.Options;

/// <summary>The outcome of parsing gdu's config files and command line.</summary>
public sealed class GduCommandLineResult
{
    private readonly GduConfigLoad config;

    /// <summary>Creates the outcome.</summary>
    /// <param name="options">The options, or null when the command line has an error.</param>
    /// <param name="error">pflag's error message, or null.</param>
    /// <param name="config">What reading the config files gave.</param>
    internal GduCommandLineResult(GduOptions? options, string? error, GduConfigLoad config)
    {
        Options = options;
        Error = error;
        this.config = config;
    }

    /// <summary>The options, or null when the command line has an error.</summary>
    public GduOptions? Options { get; }

    /// <summary>pflag's error message (printed by gdu as <c>Error: &lt;message&gt;</c>, exit 1), or null.</summary>
    public string? Error { get; }

    /// <summary>Why config files were ignored, each <c>path: reason</c>, as gdu logs them.</summary>
    public IReadOnlyList<string> ConfigErrors => [.. config.Errors.Select(lines => string.Join('\n', lines))];

    /// <summary>What was ignored in the config files that were applied (<c>x.yaml: ignoring unknown settings: ...</c>), as gdu logs it.</summary>
    public IReadOnlyList<string> ConfigWarnings => config.Warnings;

    /// <summary>
    /// The stderr lines, one item each, that gdu prints about its config files once the command line parsed
    /// (<c>gdu: ignoring the config file: ...</c>, <c>gdu: x.yaml: ignoring unknown settings: ...</c>).
    /// A line feed within an item belongs to a path or setting it quotes.
    /// </summary>
    public IReadOnlyList<string> ConfigMessages =>
        [
            .. config.Errors.SelectMany<IReadOnlyList<string>, string>(lines => [$"gdu: ignoring the config file: {lines[0]}", .. lines.Skip(1)]),
            .. ConfigWarnings.Select(warning => $"gdu: {warning}"),
        ];

    /// <summary>
    /// The whole config file <c>--write-config</c> writes: the settings of the user's own file, and what the command line
    /// changed of the defaults and the system file, but no setting for a single run (such as <c>--output-file</c>) the file does not hold.
    /// </summary>
    /// <param name="options">The options to save: <see cref="Options"/>.</param>
    public string FormatConfigFile(GduOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return GduConfigFileText.Format(options, config.Baseline, config.UserFile);
    }
}
