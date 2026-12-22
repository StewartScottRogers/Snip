using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Mcp;

/// <summary>Offers each Snip command as one MCP tool named <c>snip_&lt;command&gt;</c>.</summary>
/// <param name="commands">The commands to offer.</param>
public sealed class SnipToolCatalogue(IReadOnlyList<ISnipCommand> commands)
{
    /// <summary>The exit code of a call that was refused a program or a file change: 2, because 1 means "nothing matched" to rg and fzf.</summary>
    internal const int RefusedExitCode = 2;

    private const string ToolNamePrefix = "snip_";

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
    /// The exit code and both output streams; a usage error when the arguments do not follow the tool's
    /// input schema; <see cref="RefusedExitCode"/>, a message and no output when the command was refused a program or a
    /// file change (<see cref="SideEffectGate"/>); or <see langword="null"/> when no tool has that name.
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

        return RunCommand(command, parsed, cancellationToken);
    }

    private static string ToolName(ISnipCommand command) => ToolNamePrefix + command.Name;

    private static SnipTool DescribeTool(ISnipCommand command)
    {
        string upstream = command.Upstream.Name;
        string status = command.IsPorted
            ? $"Takes {upstream}'s own command-line options and returns its exit code, standard output and standard error. {SnipToolLimits.Describe(command.Name)}"
            : $"Not yet ported from {upstream}: every call fails.";
        return new SnipTool(ToolName(command), $"{command.Summary}. {status}", SnipToolArguments.InputSchema);
    }

    private static SnipToolResult RunCommand(ISnipCommand command, SnipToolArguments arguments, CancellationToken cancellationToken)
    {
        using StringReader input = new(arguments.StandardInput);
        using StringWriter output = new();
        using StringWriter error = new();
        IReadOnlyCollection<string> refusals = SideEffectGate.ForThisProcess.CollectRefusals();
        int exitCode = RefusedExitCode;
        try
        {
            exitCode = command.Run(new SnipInvocation(arguments.CommandLine, input, output, error, cancellationToken));
        }
        catch (Exception) when (refusals.Count > 0)
        {
            // The refusal ended the command, however the command wrapped it; it is reported below.
        }

        return refusals.Count == 0
            ? new SnipToolResult(exitCode, output.ToString(), error.ToString(), IsError: false)
            : Refuse(command, refusals.First());
    }

    // Whatever the command made of the refusal: its output would be partial, and it may have reported success.
    private static SnipToolResult Refuse(ISnipCommand command, string refusal) => new(
        RefusedExitCode,
        string.Empty,
        $"{ToolName(command)}: {refusal}. This server never starts a program or changes a file, whether a call's arguments, an environment variable or a configuration file asks for it. Run snip {command.Name} at the command line instead.\n",
        IsError: true);
}
