using System.Text.Json;
using Snip.Command.Abstractions;

namespace Snip.Mcp;

/// <summary>Offers each Snip command as one MCP tool named <c>snip_&lt;command&gt;</c>.</summary>
/// <param name="commands">The commands to offer.</param>
public sealed class SnipToolCatalogue(IReadOnlyList<ISnipCommand> commands)
{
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
    /// input schema; or <see langword="null"/> when no tool has that name.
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
            ? $"Takes {upstream}'s own command-line options and returns its exit code, standard output and standard error."
            : $"Not yet ported from {upstream}: every call fails.";
        return new SnipTool(ToolName(command), $"{command.Summary}. {status}", SnipToolArguments.InputSchema);
    }

    private static SnipToolResult RunCommand(ISnipCommand command, SnipToolArguments arguments, CancellationToken cancellationToken)
    {
        using StringReader input = new(arguments.StandardInput);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = command.Run(new SnipInvocation(arguments.CommandLine, input, output, error, cancellationToken));
        return new SnipToolResult(exitCode, output.ToString(), error.ToString(), IsError: false);
    }
}
