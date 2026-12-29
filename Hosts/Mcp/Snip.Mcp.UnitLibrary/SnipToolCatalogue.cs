using System.Globalization;
using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.UnixPaths;
using Snip.UserSettings;

namespace Snip.Mcp;

/// <summary>Offers each Snip command as one MCP tool named <c>snip_&lt;command&gt;</c>, whose calls ignore the user's settings of the upstream tools (ADR-0440).</summary>
public sealed class SnipToolCatalogue
{
    /// <summary>The most UTF-16 characters one call returns, standard output and standard error together (ADR-0348).</summary>
    public const int MaximumOutputLength = 500_000;

    private const string ToolNamePrefix = "snip_";

    private readonly IReadOnlyList<ISnipCommand> commands;
    private readonly int maximumOutputLength;

    /// <summary>Creates a catalogue whose calls return at most <see cref="MaximumOutputLength"/> characters.</summary>
    /// <param name="commands">The commands to offer.</param>
    public SnipToolCatalogue(IReadOnlyList<ISnipCommand> commands)
        : this(commands, MaximumOutputLength)
    {
    }

    /// <summary>Creates a catalogue with its own limit on what a call returns.</summary>
    /// <param name="commands">The commands to offer.</param>
    /// <param name="maximumOutputLength">The most characters one call returns, standard output and standard error together.</param>
    internal SnipToolCatalogue(IReadOnlyList<ISnipCommand> commands, int maximumOutputLength)
    {
        this.commands = commands;
        this.maximumOutputLength = maximumOutputLength;
    }

    /// <summary>Gets whether the process runs on Windows, whose names are text.</summary>
    internal bool Windows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Gets what gives the working directory's path by its bytes.</summary>
    internal Func<string> WorkingDirectory { get; init; } = PathFiles.WorkingDirectory;

    /// <summary>
    /// Describes every command's tool, in the commands' order, without running any command. The
    /// description of a command whose <see cref="ISnipCommand.IsPorted"/> is false says it is not yet ported.
    /// </summary>
    /// <returns>One tool per command.</returns>
    public IReadOnlyList<SnipTool> ListTools() => [.. commands.Select(DescribeTool)];

    /// <summary>Runs the command a tool call names.</summary>
    /// <param name="toolName">The tool name, such as <c>snip_find</c>.</param>
    /// <param name="arguments">
    /// The call's arguments object: <c>arguments</c>, an array of strings, and <c>standardInput</c>, a string.
    /// Either may be left out; a call with no arguments object passes an undefined element.
    /// </param>
    /// <param name="cancellationToken">Cancels a long-running command.</param>
    /// <returns>
    /// The exit code and both output streams; an error when the arguments do not follow the tool's input schema, when,
    /// on Linux and macOS, the command would take another file for a name that is not UTF-8 and so is not run (ADR-0491), or
    /// when the command was stopped because it wrote more than a call returns; or <see langword="null"/> when no tool has that name.
    /// </returns>
    public SnipToolResult? CallTool(string toolName, JsonElement arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(toolName);

        ISnipCommand? command = commands.FirstOrDefault(candidate => ToolName(candidate) == toolName);
        if (command is null)
        {
            return null;
        }

        SnipToolArguments parsed;
        try
        {
            parsed = SnipToolArguments.Parse(arguments);
        }
        catch (FormatException exception)
        {
            return new SnipToolResult(SnipExitCodes.UsageError, string.Empty, $"{toolName}: {exception.Message}", IsError: true);
        }

        string? refusal = UnreadableNameRefusal.Of(command.Name, parsed.CommandLine, Windows, WorkingDirectory);
        return refusal is null
            ? RunCommand(command, parsed, cancellationToken)
            : new SnipToolResult(SnipExitCodes.UsageError, string.Empty, refusal + Environment.NewLine, IsError: true);
    }

    private static string ToolName(ISnipCommand command) => ToolNamePrefix + command.Name;

    private static SnipTool DescribeTool(ISnipCommand command)
    {
        string upstream = command.Upstream.Name;
        string status = command.IsPorted
            ? $"Takes {upstream}'s own command-line options and returns its exit code, standard output and standard error. Reads none of {upstream}'s configuration files or option variables: pass every option in the call."
            : $"Not yet ported from {upstream}: every call fails.";
        return new SnipTool(ToolName(command), $"{command.Summary}. {status}", SnipToolArguments.InputSchema);
    }

    private SnipToolResult RunCommand(ISnipCommand command, SnipToolArguments arguments, CancellationToken cancellationToken)
    {
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        OutputLimit limit = new(maximumOutputLength, stop);
        using StringReader input = arguments.StandardInput is null ? new StringReader(string.Empty) : new PipedTextReader(arguments.StandardInput);
        using LimitedStringWriter output = new(limit);
        using LimitedStringWriter error = new(limit);
        int exitCode = SnipExitCodes.UsageError;
        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        try
        {
            exitCode = command.Run(new SnipInvocation(arguments.CommandLine, input, output, error, stop.Token));
        }
        catch (Exception) when (limit.IsPassed)
        {
            // The limit ended the run; it is reported below, as it is when the command swallowed the exception.
        }

        return limit.IsPassed
            ? new SnipToolResult(SnipExitCodes.UsageError, string.Empty, OutputTooLongMessage(command), IsError: true)
            : new SnipToolResult(exitCode, output.ToString(), error.ToString(), IsError: false);
    }

    private string OutputTooLongMessage(ISnipCommand command) => string.Create(
        CultureInfo.InvariantCulture,
        $"{ToolName(command)}: stopped, because the command wrote more than {maximumOutputLength:N0} characters to standard output and standard error together, the most one call returns. None of its output is returned. Ask for less, such as fewer files, a narrower pattern, fewer fields or a maximum number of results, or run snip at the command line.");
}
