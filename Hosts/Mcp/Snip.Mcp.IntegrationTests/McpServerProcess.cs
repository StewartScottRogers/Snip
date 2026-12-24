using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>The built <c>snip-mcp</c> as a child process, spoken to in MCP. Disposing it ends it and the processes it started.</summary>
internal sealed class McpServerProcess : IDisposable
{
    private static readonly string ServerPath = Path.Combine(AppContext.BaseDirectory, "Snip.Mcp.dll");

    private readonly CancellationToken _cancellationToken;

    private McpServerProcess(Process process, CancellationToken cancellationToken)
    {
        Process = process;
        _cancellationToken = cancellationToken;
        StandardError = process.StandardError.ReadToEndAsync(cancellationToken);
    }

    /// <summary>Gets the server's process.</summary>
    public Process Process { get; }

    /// <summary>Gets all the server writes to standard error, once it has ended.</summary>
    public Task<string> StandardError { get; }

    /// <summary>Starts the server this project's build made.</summary>
    /// <param name="cancellationToken">Stops waiting for the server.</param>
    /// <param name="runtimeSettings">Environment variables the server's runtime reads.</param>
    public static McpServerProcess Start(CancellationToken cancellationToken, params ReadOnlySpan<(string Name, string Value)> runtimeSettings) =>
        Start("dotnet", [ServerPath], cancellationToken, runtimeSettings);

    /// <summary>Starts the server from a program that ignores <c>SIGCHLD</c>, off Windows (ADR-0417).</summary>
    /// <param name="cancellationToken">Stops waiting for the server.</param>
    public static McpServerProcess StartWithChildExitSignalIgnored(CancellationToken cancellationToken) =>
        Start("bash", ["-c", "trap '' CHLD; exec dotnet \"$0\"", ServerPath], cancellationToken, []);

    private static McpServerProcess Start(string program, string[] arguments, CancellationToken cancellationToken, ReadOnlySpan<(string Name, string Value)> runtimeSettings)
    {
        ProcessStartInfo start = new(program, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach ((string name, string value) in runtimeSettings)
        {
            start.Environment[name] = value;
        }

        return new McpServerProcess(Process.Start(start)!, cancellationToken);
    }

    /// <summary>Creates a call of <c>snip_json</c>.</summary>
    public static string CreateJsonCall(int id, string arguments) => CreateCall(id, "snip_json", arguments);

    /// <summary>Creates a tool call.</summary>
    public static string CreateCall(int id, string tool, string arguments) =>
        $$$"""{"jsonrpc":"2.0","id":{{{id}}},"method":"tools/call","params":{"name":"{{{tool}}}","arguments":{{{arguments}}}}}""";

    /// <summary>Sends a message without waiting for an answer.</summary>
    public async Task SendAsync(string message)
    {
        await Process.StandardInput.WriteLineAsync(message.AsMemory(), _cancellationToken);
        await Process.StandardInput.FlushAsync(_cancellationToken);
    }

    /// <summary>Sends a request and reads the next answer's result. Fails when that is the answer to another request.</summary>
    public async Task<JsonElement> RequestAsync(string request)
    {
        await SendAsync(request);
        (int id, JsonElement result) = await ReadAnswerAsync();
        Assert.AreEqual(JsonElement.Parse(request).GetProperty("id").GetInt32(), id, $"Another request was answered first: {result.GetRawText()}");
        return result;
    }

    /// <summary>Reads the next answer.</summary>
    public async Task<(int Id, JsonElement Result)> ReadAnswerAsync()
    {
        string? line = await Process.StandardOutput.ReadLineAsync(_cancellationToken);
        Assert.IsNotNull(line, "snip-mcp closed its output without answering.");
        JsonElement answer = JsonElement.Parse(line);
        return (answer.GetProperty("id").GetInt32(), answer.GetProperty("result"));
    }

    /// <summary>Ends the input and waits for the server to end.</summary>
    /// <returns>Its exit code.</returns>
    public async Task<int> EndInputAsync()
    {
        Process.StandardInput.Close();
        await Process.WaitForExitAsync(_cancellationToken);
        return Process.ExitCode;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!Process.HasExited)
        {
            Process.Kill(entireProcessTree: true);
        }

        Process.Dispose();
    }
}
