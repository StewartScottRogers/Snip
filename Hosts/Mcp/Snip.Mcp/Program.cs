namespace Snip.Mcp;

/// <summary>The <c>snip-mcp</c> executable.</summary>
public static class Program
{
    /// <summary>Starts the MCP server. Until Snip.Mcp.Protocol is written it says so and exits.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code.</returns>
    public static int Main(string[] args)
    {
        System.Console.Error.WriteLine("snip-mcp: the MCP server is not yet implemented.");
        return 2;
    }
}
