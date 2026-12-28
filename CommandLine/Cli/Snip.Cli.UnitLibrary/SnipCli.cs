using Snip.Command.Abstractions;

namespace Snip.Cli;

/// <summary>
/// The top level of the <c>snip</c> command line: help, version, and dispatch of a subcommand
/// to the command that owns it.
/// </summary>
public static class SnipCli
{
    /// <summary>The version <c>snip --version</c> reports.</summary>
    public const string Version = "0.1.0";

    /// <summary>Runs one <c>snip</c> command line.</summary>
    /// <param name="commands">Every available command.</param>
    /// <param name="invocation">The whole command line after <c>snip</c>, and the standard streams.</param>
    /// <returns>The exit code.</returns>
    public static int Run(IReadOnlyList<ISnipCommand> commands, SnipInvocation invocation)
    {
        string name = invocation.Arguments.Count == 0 ? "--help" : invocation.Arguments[0];
        return name switch
        {
            "--help" or "-h" => WriteUsage(commands, invocation.Output),
            "--version" => WriteVersion(invocation.Output),
            "--ai-help" => AiHelpWriter.Write(commands, invocation.Arguments.Skip(1).ToArray(), invocation.Output, invocation.Error),
            _ => RunCommand(commands, name, invocation),
        };
    }

    private static int WriteVersion(TextWriter output)
    {
        output.WriteLine($"snip {Version}");
        return SnipExitCodes.Success;
    }

    private static int RunCommand(IReadOnlyList<ISnipCommand> commands, string name, SnipInvocation invocation)
    {
        ISnipCommand? command = commands.FirstOrDefault(candidate => candidate.Name == name);
        if (command is null)
        {
            invocation.Error.WriteLine($"snip: unknown command '{name}'. Run 'snip --help' for the list of commands.");
            return SnipExitCodes.UsageError;
        }

        return command.Run(invocation with { Arguments = invocation.Arguments.Skip(1).ToArray() });
    }

    private static int WriteUsage(IReadOnlyList<ISnipCommand> commands, TextWriter output)
    {
        output.WriteLine("Usage: snip <command> [options]");
        output.WriteLine();
        output.WriteLine("Commands:");
        int width = commands.Count == 0 ? 0 : commands.Max(command => command.Name.Length);
        foreach (ISnipCommand command in commands)
        {
            string description = CommandLoading.DescribeOr(() => $"{command.Summary} (from {command.Upstream.Name})");
            output.WriteLine($"  {command.Name.PadRight(width)}  {description}");
        }

        output.WriteLine();
        output.WriteLine("Options:");
        output.WriteLine("  -h, --help              Print this help");
        output.WriteLine("  --version               Print the version");
        output.WriteLine("  --ai-help [category]    Print Markdown help for AI agents ('all' for everything)");

        return SnipExitCodes.Success;
    }
}
