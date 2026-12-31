using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Searcher.Search;
using Snip.Ripgrep.Searching;
using Snip.StandardStreams;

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
        RipgrepErrorWriter error = new(invocation.Error, environment.ErrorIsTerminal(invocation));
        DiskConfigFileReader configReader = new(environment.WorkingDirectory, environment.IsWindows);
        string? configPath = environment.ReadVariable("RIPGREP_CONFIG_PATH");
        IReadOnlyList<string> arguments = environment.KeepArgumentBytes(invocation.Arguments);
        RipgrepParseResult parsed = RipgrepCommandLineParser.Parse(arguments, configPath, configReader);
        if (parsed.Settings is not RipgrepSettings settings)
        {
            if (parsed.SettingsWithoutPattern is RipgrepSettings incomplete)
            {
                WriteMessages(parsed, incomplete, error);
                LogConfig(parsed, configPath, error, environment);
                _ = StartLog(incomplete, MessagesFor(incomplete, error), environment);
            }
            else
            {
                LogConfig(parsed, configPath, error, environment);
            }

            WriteError(parsed, error);
            return Failed;
        }

        WriteMessages(parsed, settings, error);
        LogConfig(parsed, configPath, error, environment);
        if (ByteArguments.Refusal(arguments, settings) is string refusal)
        {
            error.WriteLine("rg: " + refusal);
            return Failed;
        }

        try
        {
            return Run(settings, invocation, error, environment);
        }
        catch (RipgrepStoppedException stopped)
        {
            stopped.WriteTo(error);
            return Failed;
        }
    }

    private static int Run(RipgrepSettings settings, SnipInvocation invocation, RipgrepErrorWriter error, RipgrepEnvironment environment)
    {
        if (settings.SpecialMode != RipgrepSpecialMode.None)
        {
            invocation.Output.Write(RipgrepTexts.For(settings.SpecialMode, environment.IsWindows));
            return Success;
        }

        SearchEncoding encoding = settings.Encoding is string label ? SearchEncoding.FromLabel(label) : SearchEncoding.Auto;
        RipgrepMessages messages = MessagesFor(settings, error);
        RipgrepLog? log = StartLog(settings, messages, environment);
        if (settings.RunMode is RipgrepRunMode.Search or RipgrepRunMode.Files)
        {
            using CancellableCalls calls = new(invocation.Cancellation);
            return new RipgrepRun(settings, encoding, messages, log, invocation, environment, calls).Run();
        }

        return PrintText(settings, invocation, environment, log);
    }

    // The list of types, or a text of --generate.
    private static int PrintText(RipgrepSettings settings, SnipInvocation invocation, RipgrepEnvironment environment, RipgrepLog? log)
    {
        RipgrepRun.LogHyperlinkFormat(log, settings, environment);
        string? types = settings.RunMode == RipgrepRunMode.TypeList ? FileTypes.Read(settings).FormatTypeList() : null;
        _ = SearchThreads.Count(settings, isOneFile: false, environment, log);
        try
        {
            invocation.Output.Write(types ?? RipgrepTexts.For(settings.GenerateKind!.Value, environment.IsWindows));
        }
        catch (OutputWriteFailedException) when (types is not null)
        {
            // rg says nothing of a list of types that it cannot write.
        }

        return types is "" ? NothingListed : Success;
    }

    private static RipgrepMessages MessagesFor(RipgrepSettings settings, RipgrepErrorWriter error) =>
        new(error, !settings.NoMessages, !settings.NoIgnoreMessages);

    private static RipgrepLog? StartLog(RipgrepSettings settings, RipgrepMessages messages, RipgrepEnvironment environment)
    {
        RipgrepLog? log = RipgrepLog.For(messages, settings.LogLevel, environment.IsWindows);
        log?.Write(LogSource.WorkingDirectory, "read CWD from environment: " + environment.WorkingDirectory);
        return log;
    }

    private static void LogConfig(RipgrepParseResult parsed, string? configPath, RipgrepErrorWriter error, RipgrepEnvironment environment)
    {
        if (parsed.Config is RipgrepConfigStage stage && RipgrepLog.For(new RipgrepMessages(error, true, true), stage.LogLevel, environment.IsWindows) is RipgrepLog log)
        {
            ConfigStageLog.Write(log, stage, configPath);
        }
    }

    private static void WriteMessages(RipgrepParseResult parsed, RipgrepSettings settings, RipgrepErrorWriter error)
    {
        bool isShown = !settings.NoMessages && settings.SpecialMode == RipgrepSpecialMode.None;
        foreach (string message in isShown ? parsed.Messages : [])
        {
            error.WriteLine(message);
        }
    }

    private static void WriteError(RipgrepParseResult parsed, RipgrepErrorWriter error)
    {
        error.WriteLine(parsed.Error!);
        if (parsed.Advice is not null)
        {
            error.WriteLine(parsed.Advice);
        }
    }
}
