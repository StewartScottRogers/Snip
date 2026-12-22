using Snip.Command.Abstractions;
using Snip.Ripgrep.Options.Flags;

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
        RipgrepParseResult parsed = RipgrepCommandLineParser.Parse(invocation.Arguments, environment.ReadVariable("RIPGREP_CONFIG_PATH"), configReader);
        if (parsed.Settings is not RipgrepSettings settings)
        {
            invocation.Error.Write(parsed.Error + "\n");
            return Failed;
        }

        if (!settings.NoMessages && settings.SpecialMode == RipgrepSpecialMode.None)
        {
            WriteMessages(parsed.Messages, invocation);
        }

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
        if (settings.GenerateKind is RipgrepGenerateKind kind && settings.RunMode == RipgrepRunMode.Generate)
        {
            invocation.Output.Write(RipgrepTexts.For(kind, environment.IsWindows));
            return Success;
        }

        return settings.RunMode == RipgrepRunMode.TypeList ? ListTypes(settings, invocation) : new RipgrepRun(settings, invocation, environment).Run();
    }

    private static int ListTypes(RipgrepSettings settings, SnipInvocation invocation)
    {
        string types = FileTypes.Read(settings).FormatTypeList();
        invocation.Output.Write(types);
        return types.Length > 0 ? Success : NothingListed;
    }

    private static void WriteMessages(IReadOnlyList<string> messages, SnipInvocation invocation)
    {
        foreach (string message in messages)
        {
            invocation.Error.Write(message + "\n");
        }
    }
}
