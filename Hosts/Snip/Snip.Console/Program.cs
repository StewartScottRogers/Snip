using Snip.Cli;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Console;

/// <summary>The <c>snip</c> executable.</summary>
public static class Program
{
    /// <summary>Runs one <c>snip</c> command line against the process's standard streams.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code.</returns>
    public static int Main(string[] args)
    {
        SnipInvocation invocation = new(args, System.Console.In, System.Console.Out, System.Console.Error, CancellationToken.None);
        return SnipCli.Run(CommandCatalogue.All, invocation);
    }
}
