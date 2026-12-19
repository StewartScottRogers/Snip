namespace Snip.Fzf.Options.Typed.Walker;

/// <summary>fzf 0.76.0's built-in directory walker after its options (<c>Options.WalkerOpts</c>, <c>WalkerRoot</c> and <c>WalkerSkip</c>).</summary>
/// <param name="Files">Whether files are listed (<c>--walker=file</c>).</param>
/// <param name="Directories">Whether directories are listed (<c>--walker=dir</c>).</param>
/// <param name="Follow">Whether symbolic links are followed (<c>--walker=follow</c>).</param>
/// <param name="Hidden">Whether hidden files and directories are listed (<c>--walker=hidden</c>).</param>
/// <param name="Roots">The directories walked (<c>--walker-root</c>).</param>
/// <param name="Skip">The directory names skipped (<c>--walker-skip</c>).</param>
public sealed record FzfWalkerSettings(
    bool Files,
    bool Directories,
    bool Follow,
    bool Hidden,
    IReadOnlyList<string> Roots,
    IReadOnlyList<string> Skip)
{
    /// <summary>The names <c>--walker</c> takes; an empty name is ignored.</summary>
    private static readonly string[] Flags = ["file", "dir", "follow", "hidden", ""];

    /// <summary>fzf's defaults: <c>--walker=file,follow,hidden</c>, <c>--walker-root=.</c> and <c>--walker-skip=.git,node_modules</c>.</summary>
    public static FzfWalkerSettings Default { get; } = new(true, false, true, true, ["."], [".git", "node_modules"]);

    /// <summary>
    /// The walker settings the options leave: each of <c>--walker</c>, <c>--walker-root</c> and <c>--walker-skip</c>
    /// replaces its earlier value, so the last one counts; a skip list drops its empty names.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The walker settings.</returns>
    public static FzfWalkerSettings From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        FzfWalkerSettings settings = options.InteractiveSettings.TryGetValue("walker", out string? walker) ? ParseFlags(walker!) : Default;
        if (options.InteractiveSettings.TryGetValue("walker-root", out string? roots))
        {
            settings = settings with { Roots = roots!.Split('\n') };
        }

        return options.InteractiveSettings.TryGetValue("walker-skip", out string? skip)
            ? settings with { Skip = skip!.Split(',', StringSplitOptions.RemoveEmptyEntries) }
            : settings;
    }

    /// <summary>
    /// fzf's <c>parseWalkerOpts</c>: comma-separated <c>file</c>, <c>dir</c>, <c>follow</c> and <c>hidden</c>,
    /// ignoring case and empty names, at least one of <c>file</c> and <c>dir</c>; the roots and skipped names stay the defaults.
    /// </summary>
    internal static FzfWalkerSettings ParseFlags(string value)
    {
        string[] names = value.ToLowerInvariant().Split(',');
        string? invalid = names.FirstOrDefault(name => !Flags.Contains(name));
        if (invalid is not null)
        {
            throw new FzfOptionsException($"invalid walker option: {invalid}");
        }

        FzfWalkerSettings settings = Default with
        {
            Files = names.Contains("file"),
            Directories = names.Contains("dir"),
            Follow = names.Contains("follow"),
            Hidden = names.Contains("hidden"),
        };
        return settings.Files || settings.Directories ? settings : throw new FzfOptionsException("at least one of 'file' or 'dir' should be specified");
    }
}
