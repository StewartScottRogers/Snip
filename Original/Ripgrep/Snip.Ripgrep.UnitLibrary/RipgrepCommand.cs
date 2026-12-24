using Snip.Command.Abstractions;
using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Searcher.Search;
using Snip.Ripgrep.Searching;

namespace Snip.Ripgrep;

/// <summary>
/// <c>snip search</c>: search file contents recursively for a pattern, honouring ignore files. Ported from ripgrep (https://github.com/BurntSushi/ripgrep).
/// </summary>
public sealed class RipgrepCommand : ISnipCommand
{
    private const int Success = 0;
    private const int NothingListed = 1;
    private const int Failed = 2;

    private readonly Func<RipgrepEnvironment> readEnvironment;

    /// <summary>Creates the command for the machine this process runs on.</summary>
    public RipgrepCommand()
        : this(RipgrepEnvironment.ForThisMachine)
    {
    }

    /// <summary>Creates the command for a machine tests describe.</summary>
    /// <param name="readEnvironment">Reads the machine at the start of each run.</param>
    internal RipgrepCommand(Func<RipgrepEnvironment> readEnvironment) => this.readEnvironment = readEnvironment;

    /// <inheritdoc/>
    public string Name => "search";

    /// <inheritdoc/>
    public string Summary => "Search file contents recursively for a pattern, honouring ignore files";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("ripgrep", new Uri("https://github.com/BurntSushi/ripgrep"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => RipgrepAiHelp.Text;

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        RipgrepEnvironment environment = readEnvironment();
        DiskConfigFileReader configReader = new(environment.WorkingDirectory, environment.IsWindows);
        string? configPath = environment.ReadVariable("RIPGREP_CONFIG_PATH");
        RipgrepParseResult parsed = RipgrepCommandLineParser.Parse(invocation.Arguments, configPath, configReader);
        if (parsed.Settings is not RipgrepSettings settings)
        {
            if (parsed.SettingsWithoutPattern is RipgrepSettings incomplete)
            {
                WriteMessages(parsed, incomplete, invocation);
                LogConfig(parsed, configPath, invocation, environment);
                _ = StartLog(incomplete, MessagesFor(incomplete, invocation), environment);
            }
            else
            {
                LogConfig(parsed, configPath, invocation, environment);
            }

            invocation.Error.Write(parsed.Error + "\n");
            return Failed;
        }

        WriteMessages(parsed, settings, invocation);
        LogConfig(parsed, configPath, invocation, environment);
        try
        {
            return Run(settings, invocation, environment);
        }
        catch (RipgrepStoppedException stopped)
        {
            invocation.Error.Write(stopped.Message + "\n");
            return Failed;
        }
    }

    private static int Run(RipgrepSettings settings, SnipInvocation invocation, RipgrepEnvironment environment)
    {
        if (settings.SpecialMode != RipgrepSpecialMode.None)
        {
            invocation.Output.Write(RipgrepTexts.For(settings.SpecialMode, environment.IsWindows));
            return Success;
        }

        RipgrepUnportedOptions.Refuse(settings);
        SearchEncoding encoding = settings.Encoding is string label ? SearchEncoding.FromLabel(label) : SearchEncoding.Auto;
        RipgrepMessages messages = MessagesFor(settings, invocation);
        RipgrepLog? log = StartLog(settings, messages, environment);
        if (settings.RunMode is RipgrepRunMode.Search or RipgrepRunMode.Files)
        {
            return new RipgrepRun(settings, encoding, messages, log, invocation, environment).Run();
        }

        return PrintText(settings, invocation, environment, log);
    }

    // The list of types, or a text of --generate.
    private static int PrintText(RipgrepSettings settings, SnipInvocation invocation, RipgrepEnvironment environment, RipgrepLog? log)
    {
        RipgrepRun.LogHyperlinkFormat(log, settings, environment);
        string? types = settings.RunMode == RipgrepRunMode.TypeList ? FileTypes.Read(settings).FormatTypeList() : null;
        _ = SearchThreads.Count(settings, isOneFile: false, environment, log);
        invocation.Output.Write(types ?? RipgrepTexts.For(settings.GenerateKind!.Value, environment.IsWindows));
        return types is "" ? NothingListed : Success;
    }

    private static RipgrepMessages MessagesFor(RipgrepSettings settings, SnipInvocation invocation) =>
        new(invocation.Error, !settings.NoMessages, !settings.NoIgnoreMessages);

    private static RipgrepLog? StartLog(RipgrepSettings settings, RipgrepMessages messages, RipgrepEnvironment environment)
    {
        RipgrepLog? log = RipgrepLog.For(messages, settings.LogLevel, environment.IsWindows);
        log?.Write(LogSource.WorkingDirectory, "read CWD from environment: " + environment.WorkingDirectory);
        return log;
    }

    private static void LogConfig(RipgrepParseResult parsed, string? configPath, SnipInvocation invocation, RipgrepEnvironment environment)
    {
        if (parsed.Config is RipgrepConfigStage stage && RipgrepLog.For(new RipgrepMessages(invocation.Error, true, true), stage.LogLevel, environment.IsWindows) is RipgrepLog log)
        {
            ConfigStageLog.Write(log, stage, configPath);
        }
    }

    private static void WriteMessages(RipgrepParseResult parsed, RipgrepSettings settings, SnipInvocation invocation)
    {
        bool isShown = !settings.NoMessages && settings.SpecialMode == RipgrepSpecialMode.None;
        foreach (string message in isShown ? parsed.Messages : [])
        {
            invocation.Error.Write(message + "\n");
        }
    }
}
