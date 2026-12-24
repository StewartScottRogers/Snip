namespace Snip.Mcp.Protocol;

/// <summary>A Model Context Protocol server that offers tools to one client over a pair of streams.</summary>
public sealed class McpServer
{
    /// <summary>The most tool calls in progress at once; one more is refused with a tool error (ADR-0348).</summary>
    public const int MaximumCallsInProgress = 16;

    private readonly McpServerInfo _serverInfo;

    private readonly IReadOnlyList<IMcpTool> _tools;

    /// <summary>Creates a server.</summary>
    /// <param name="serverInfo">The name and version the server gives its client.</param>
    /// <param name="tools">The tools, in the order <c>tools/list</c> gives them.</param>
    /// <exception cref="ArgumentException">Two tools have the same name.</exception>
    public McpServer(McpServerInfo serverInfo, IEnumerable<IMcpTool> tools)
    {
        ArgumentNullException.ThrowIfNull(serverInfo);
        ArgumentNullException.ThrowIfNull(tools);
        _serverInfo = serverInfo;
        _tools = [.. tools];
        if (_tools.CountBy(tool => tool.Name, StringComparer.Ordinal).FirstOrDefault(count => count.Value > 1).Key is { } repeatedName)
        {
            throw new ArgumentException($"Two tools are named '{repeatedName}'.", nameof(tools));
        }
    }

    /// <summary>
    /// Answers the client's messages, one JSON-RPC message per line, until the input ends and every tool call
    /// in progress has been answered.
    /// </summary>
    /// <param name="input">The client's messages. The server does not close it.</param>
    /// <param name="output">Receives the responses and nothing else. The server does not close it.</param>
    /// <param name="cancellationToken">Stops the server and cancels the tool calls in progress.</param>
    /// <returns>A task that ends when the server has stopped.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="IOException">The input could not be read or the output could not be written.</exception>
    public async Task RunAsync(Stream input, Stream output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        await new McpSession(_serverInfo, _tools, input, output).RunAsync(cancellationToken);
    }
}
