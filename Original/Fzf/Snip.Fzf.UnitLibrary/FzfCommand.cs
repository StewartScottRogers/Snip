using Snip.Command.Abstractions;
using Snip.Fzf.Options;
using Snip.UserSettings;

namespace Snip.Fzf;

/// <summary>
/// <c>snip fuzzy</c>: rank lines by fuzzy match against a query. Ported from fzf (https://github.com/junegunn/fzf).
/// Without <c>-f</c>/<c>--filter</c> it is the interactive finder on the controlling terminal; with it, the headless mode. <c>--man</c>
/// and the shell integration scripts (<c>--bash</c>, <c>--zsh</c>, <c>--fish</c>, <c>--nushell</c>) print fzf's texts.
/// </summary>
public sealed class FzfCommand : ISnipCommand
{
    /// <summary>The line fzf 0.76.0's <c>--version</c> prints, without its newline.</summary>
    internal const string VersionLine = "0.76.0 (96b2a980)";

    private readonly Func<string, string?> readEnvironmentVariable;
    private readonly Func<string, FzfDefaultOptionsFile> readDefaultOptionsFile;
    private readonly FzfFilterMode filterMode;
    private readonly FzfFinderMode finderMode;

    /// <summary>Creates the command over the process's environment, terminal and the real disk.</summary>
    public FzfCommand()
        : this(UserSettingsGate.ReadVariable, FzfDiskDefaultOptionsFile.Read, FzfFinderSystem.ForThisMachine())
    {
    }

    /// <summary>Creates the command over the given environment, default options file reader and machine.</summary>
    /// <param name="readEnvironmentVariable">Reads <c>FZF_DEFAULT_OPTS</c> and <c>FZF_DEFAULT_OPTS_FILE</c>.</param>
    /// <param name="readDefaultOptionsFile">Reads the file <c>FZF_DEFAULT_OPTS_FILE</c> names.</param>
    /// <param name="finderSystem">What the filter and the interactive finder use of the machine.</param>
    internal FzfCommand(Func<string, string?> readEnvironmentVariable, Func<string, FzfDefaultOptionsFile> readDefaultOptionsFile, FzfFinderSystem finderSystem)
    {
        this.readEnvironmentVariable = readEnvironmentVariable;
        this.readDefaultOptionsFile = readDefaultOptionsFile;
        filterMode = new FzfFilterMode(finderSystem);
        finderMode = new FzfFinderMode(finderSystem);
    }

    /// <inheritdoc/>
    public string Name => "fuzzy";

    /// <inheritdoc/>
    public string Summary => "Rank lines by fuzzy match against a query";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("fzf", new Uri("https://github.com/junegunn/fzf"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => FzfAiHelp.Text;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);

        // The script of a popup ends the finder's arguments with fzf's hidden --proxy-script and its own path.
        IReadOnlyList<string> arguments = invocation.Arguments;
        string? popupScript = null;
        if (arguments.Count >= 2 && arguments[^2] == FzfPopupBecome.ScriptOption)
        {
            popupScript = arguments[^1];
            arguments = [.. arguments.SkipLast(2)];
        }

        FzfOptionsParseResult parsed = FzfOptionsParser.Parse(arguments, readEnvironmentVariable, readDefaultOptionsFile);
        if (parsed.Options is not { } options)
        {
            invocation.Error.Write(parsed.ErrorMessage + "\n");
            return FzfOptionsParseResult.ErrorExitCode;
        }

        if (ShownText(options) is { } shown)
        {
            invocation.Output.Write(shown);
            return SnipExitCodes.Success;
        }

        // ISnipCommand.Run is synchronous; both modes run on the thread pool, so waiting cannot deadlock.
        return Task.Run(() => FzfFilterMode.Handles(options) ? filterMode.RunAsync(options, invocation) : finderMode.RunAsync(options, invocation, popupScript))
            .GetAwaiter().GetResult();
    }

    /// <summary>
    /// The text <c>--help</c>, <c>--version</c>, <c>--man</c> or a shell option (<c>--bash</c>, <c>--zsh</c>,
    /// <c>--fish</c>, <c>--nushell</c>) asks fzf to print instead of running. The options hold at most one of them:
    /// the last given wins.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The text to print, or <see langword="null"/> when none of them was given.</returns>
    private static string? ShownText(FzfOptions options) => options switch
    {
        { ShowHelp: true } => FzfHelpText.Text,
        { ShowVersion: true } => VersionLine + "\n",
        { ShowManual: true } => FzfManualText.Text,
        { ShellIntegration: not FzfShellIntegration.None } => FzfShellScripts.For(options.ShellIntegration),
        _ => null,
    };
}
