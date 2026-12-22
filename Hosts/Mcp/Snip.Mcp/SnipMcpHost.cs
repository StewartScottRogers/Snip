using System.Reflection;
using Snip.Command.Abstractions;
using Snip.Composition;
using Snip.Mcp.Protocol;
using Snip.SideEffects;

namespace Snip.Mcp;

/// <summary>
/// Serves every command of <see cref="CommandCatalogue"/> as an MCP tool over a pair of streams. No command starts a program or
/// changes a file: the process's <see cref="SideEffectGate"/> is closed before the first call (ADR-0187).
/// </summary>
internal static class SnipMcpHost
{
    /// <summary>The exit code when the client's streams fail.</summary>
    internal const int StreamFailureExitCode = 1;

    /// <summary>Answers the client until its input ends.</summary>
    /// <param name="input">The client's messages.</param>
    /// <param name="output">Receives the MCP responses and nothing else.</param>
    /// <param name="error">Receives a message when a stream fails.</param>
    /// <param name="cancellationToken">Stops the server.</param>
    /// <returns>
    /// <see cref="SnipExitCodes.Success"/> when the input ended, or <see cref="StreamFailureExitCode"/> when the
    /// input could not be read or the output could not be written.
    /// </returns>
    public static async Task<int> RunAsync(Stream input, Stream output, TextWriter error, CancellationToken cancellationToken)
    {
        SideEffectGate.ForThisProcess.Close();
        SnipToolCatalogue catalogue = new(CommandCatalogue.AllWithReadOnlyDatabaseFiles);
        McpServerInfo serverInfo = new("snip-mcp", typeof(SnipMcpHost).Assembly.GetName().Version!.ToString(fieldCount: 3));
        McpServer server = new(serverInfo, catalogue.ListTools().Select(tool => new SnipMcpTool(tool, catalogue)));
        try
        {
            await server.RunAsync(input, output, cancellationToken);
            return SnipExitCodes.Success;
        }
        catch (IOException exception)
        {
            await error.WriteLineAsync($"snip-mcp: {exception.Message}");
            return StreamFailureExitCode;
        }
    }
}
