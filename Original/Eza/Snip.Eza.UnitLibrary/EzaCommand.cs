using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Eza.Listing;
using Snip.Eza.Options;
using Snip.Eza.Render.Names;
using Snip.Eza.Settings;

namespace Snip.Eza;

/// <summary>
/// <c>snip list</c>: list directory contents with metadata, sorting and tree views. Ported from eza (https://github.com/eza-community/eza),
/// an independent reimplementation; eza is licensed under the EUPL-1.2. Parses through <c>Snip.Eza.Options</c>, filters and sorts
/// through <c>Snip.Eza.Sorting</c>, walks through <c>Snip.Eza.Tree</c> and prints through <c>Snip.Eza.Render</c>.
/// </summary>
public sealed class EzaCommand : ISnipCommand
{
    /// <summary>What <c>--version</c> prints: a first line of Snip's own (ADR-0275), then the version and address eza 0.23.5 prints, measured with its output to a pipe.</summary>
    internal const string VersionText = "snip list - a reimplementation of eza's command line, at eza's version\nv0.23.5 [+git]\nhttps://github.com/eza-community/eza\n\n";

    private readonly EzaHost host;

    /// <summary>Creates the command over the running process's environment, console, clock and disk.</summary>
    public EzaCommand()
        : this(EzaHost.Process)
    {
    }

    /// <summary>Creates the command over the given host.</summary>
    /// <param name="host">The environment, terminal, clock, disk and platform.</param>
    internal EzaCommand(EzaHost host) => this.host = host;

    /// <inheritdoc/>
    public string Name => "list";

    /// <inheritdoc/>
    public string Summary => "List directory contents with metadata, sorting and tree views";

    /// <inheritdoc/>
    public UpstreamReference Upstream { get; } = new("eza", new Uri("https://github.com/eza-community/eza"));

    /// <inheritdoc/>
    public bool IsPorted => true;

    /// <inheritdoc/>
    public string AiHelp => EzaAiHelp.Text;

    /// <summary>Gets the program name eza's usage lines name: <c>eza</c>, with the running executable's extension (<c>eza.exe</c> on Windows).</summary>
    internal static string ProgramName => "eza" + Path.GetExtension(Environment.ProcessPath);

    /// <inheritdoc/>
    public int Run(SnipInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        EzaOptionsParseResult parsed = EzaOptionsParser.Parse(invocation.Arguments, ProgramName, host.ReadEnvironmentVariable, host.Windows);
        if (parsed.Options is not { } options)
        {
            invocation.Error.Write(ForStandardError(parsed.ErrorText!, invocation));
            return parsed.ExitCode;
        }

        if (options.Help || options.Version)
        {
            invocation.Output.Write(options.Help ? SnipListHelpText.For(host.Windows) : VersionText);
            return SnipExitCodes.Success;
        }

        return List(options, invocation);
    }

    private int List(EzaOptions options, SnipInvocation invocation)
    {
        EzaSettingsResult built = new EzaSettingsBuilder(host, host.OutputIsTerminal(invocation), host.TerminalWidth(invocation)).Build(options);
        if (built.Settings is not { } settings)
        {
            invocation.Error.Write(ForStandardError(built.ErrorText!, invocation));
            return built.ExitCode;
        }

        // A cancelled run stops at its next read of standard input or of an entry, and --code at its next file or line (ADR-0587, ADR-0589).
        using CancellableCalls calls = new(invocation.Cancellation);
        IReadOnlyList<string>? paths = options.Files.Count > 0
            ? FilesByTheirBytes(options.Files, invocation.Arguments)
            : EzaStandardInputNames.Read(options.Stdin || !NothingIsPiped(invocation), calls.Watch(invocation.Input), settings.StdinSeparator);
        if (paths is null)
        {
            invocation.Error.Write(EzaStandardInputNames.NotUtf8Text);
            return SnipExitCodes.UsageError;
        }

        return new EzaListingWriter(settings, host, invocation).Write(paths);
    }

    // Without a FILE eza reads names unless standard input is a terminal; a host given no standard input counts as one (ADR-0583).
    private bool NothingIsPiped(SnipInvocation invocation) =>
        invocation.Input is NoStandardInputReader || host.InputIsTerminal(invocation);

    // A usage error quotes arguments and variables, which a glob fills with file names (ADR-0415). Its line feeds stay.
    private string ForStandardError(string message, SnipInvocation invocation) =>
        host.ErrorIsTerminal(invocation)
            ? string.Join('\n', message.Split('\n').Select(line => ControlCharacters.Escape(line, true)))
            : message;

    // Only the FILE arguments: every other argument is text to eza too.
    private IReadOnlyList<string> FilesByTheirBytes(IReadOnlyList<string> files, IReadOnlyList<string> arguments)
    {
        IReadOnlyList<string> byBytes = host.KeepArgumentBytes(arguments);
        return ReferenceEquals(byBytes, arguments)
            ? files
            : EzaOptionsParser.Parse(byBytes, ProgramName, host.ReadEnvironmentVariable, host.Windows).Options?.Files ?? files;
    }
}
