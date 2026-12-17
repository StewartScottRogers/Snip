using System.Diagnostics.CodeAnalysis;

namespace Snip.Mcp;

/// <summary>The <c>snip-mcp</c> executable.</summary>
[ExcludeFromCodeCoverage(Justification = "Serves the process's real standard streams, which a unit test cannot replace; Snip.Mcp.IntegrationTests runs it (ADR-0008).")]
public static class Program
{
    /// <summary>Serves Snip's commands as MCP tools over standard input and output until the input ends.</summary>
    /// <returns>A task whose result is the exit code.</returns>
    public static Task<int> Main() =>
        SnipMcpHost.RunAsync(System.Console.OpenStandardInput(), System.Console.OpenStandardOutput(), System.Console.Error, CancellationToken.None);
}
