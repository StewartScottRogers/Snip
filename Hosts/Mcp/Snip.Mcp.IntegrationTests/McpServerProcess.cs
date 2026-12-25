using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>
/// The built <c>snip-mcp</c> as a child process, spoken to in MCP. Disposing it ends it and the processes it started. A wait that
/// is cancelled, as when the test passes its time limit, fails with what was waited for and what the server had done until then.
/// </summary>
internal sealed class McpServerProcess : IDisposable
{
    private static readonly string ServerPath = Path.Combine(AppContext.BaseDirectory, "Snip.Mcp.dll");

    private readonly CancellationToken _cancellationToken;
    private readonly Stopwatch _sinceStart = Stopwatch.StartNew();
    private readonly StringBuilder _standardError = new();

    // The ids of the requests sent and not answered, in the order sent.
    private readonly List<int> _unanswered = [];

    // What was sent and answered, and when, to tell one slow step from many.
    private readonly List<string> _history = [];

    private McpServerProcess(Process process, CancellationToken cancellationToken)
    {
        Process = process;
        _cancellationToken = cancellationToken;
        StandardError = ReadStandardErrorAsync();
    }

    /// <summary>Gets the server's process.</summary>
    public Process Process { get; }

    /// <summary>Gets all the server writes to standard error, once it has ended.</summary>
    public Task<string> StandardError { get; }

    /// <summary>Starts the server this project's build made.</summary>
    /// <param name="cancellationToken">Stops waiting for the server.</param>
    /// <param name="runtimeSettings">Environment variables the server's runtime reads.</param>
    public static McpServerProcess Start(CancellationToken cancellationToken, params ReadOnlySpan<(string Name, string Value)> runtimeSettings) =>
        Start("dotnet", [ServerPath], folder: null, cancellationToken, runtimeSettings);

    /// <summary>Starts the server this project's build made in a folder.</summary>
    /// <param name="folder">The working folder.</param>
    /// <param name="cancellationToken">Stops waiting for the server.</param>
    /// <param name="variables">Environment variables the server gets besides this process's.</param>
    public static McpServerProcess StartIn(string folder, CancellationToken cancellationToken, params ReadOnlySpan<(string Name, string Value)> variables) =>
        Start("dotnet", [ServerPath], folder, cancellationToken, variables);

    /// <summary>Starts the server from a program that ignores <c>SIGCHLD</c>, off Windows (ADR-0417).</summary>
    /// <param name="cancellationToken">Stops waiting for the server.</param>
    public static McpServerProcess StartWithChildExitSignalIgnored(CancellationToken cancellationToken) =>
        Start("bash", ["-c", "trap '' CHLD; exec dotnet \"$0\"", ServerPath], folder: null, cancellationToken, []);

    private static McpServerProcess Start(string program, string[] arguments, string? folder, CancellationToken cancellationToken, ReadOnlySpan<(string Name, string Value)> variables)
    {
        ProcessStartInfo start = new(program, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            WorkingDirectory = folder ?? string.Empty,
        };
        foreach ((string name, string value) in variables)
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

    /// <summary>Sends messages, one on each line, without waiting for an answer.</summary>
    public async Task SendAsync(string messages)
    {
        List<int> ids = [.. messages.Split('\n').Select(IdOf).OfType<int>()];
        _unanswered.AddRange(ids);
        Record(ids.Count == 0 ? "sent a notification" : $"sent {string.Join(", ", ids)}");
        await WaitAsync("the server to take the messages", async () =>
        {
            await Process.StandardInput.WriteLineAsync(messages.AsMemory(), _cancellationToken);
            await Process.StandardInput.FlushAsync(_cancellationToken);
            return true;
        });
    }

    /// <summary>Sends a request and reads the next answer's result. Fails when that is the answer to another request.</summary>
    public async Task<JsonElement> RequestAsync(string request)
    {
        await SendAsync(request);
        (int id, JsonElement result) = await ReadAnswerAsync();
        Assert.AreEqual(IdOf(request), id, $"Another request was answered first: {result.GetRawText()}");
        return result;
    }

    /// <summary>Reads the next answer.</summary>
    public async Task<(int Id, JsonElement Result)> ReadAnswerAsync()
    {
        string? line = await WaitAsync("an answer", async () => await Process.StandardOutput.ReadLineAsync(_cancellationToken));
        Assert.IsNotNull(line, "snip-mcp closed its output without answering.");
        JsonElement answer = JsonElement.Parse(line);
        int id = answer.GetProperty("id").GetInt32();
        _unanswered.Remove(id);
        Record($"answered {id}");
        return (id, answer.GetProperty("result"));
    }

    /// <summary>Ends the input and waits for the server to end.</summary>
    /// <returns>Its exit code.</returns>
    public async Task<int> EndInputAsync()
    {
        Process.StandardInput.Close();
        Record("closed the input");
        return await WaitAsync("the server to end after its input", async () =>
        {
            await Process.WaitForExitAsync(_cancellationToken);
            return Process.ExitCode;
        });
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

    private static int? IdOf(string message) =>
        JsonElement.Parse(message).TryGetProperty("id", out JsonElement id) ? id.GetInt32() : null;

    private async Task<T> WaitAsync<T>(string awaited, Func<Task<T>> wait)
    {
        try
        {
            return await wait();
        }
        catch (OperationCanceledException) when (_cancellationToken.IsCancellationRequested)
        {
            string unanswered = _unanswered.Count == 0 ? "none" : string.Join(", ", _unanswered);
            throw new AssertFailedException(
                $"Stopped after {SecondsSinceStart()} s while waiting for {awaited}. Requests not answered: {unanswered}. The server: {DescribeServer()}. " +
                $"Its standard error: '{StandardErrorSoFar()}'. Before that: {string.Join("; ", _history)}. {ComputerState.DescribeAround(Process)}");
        }
    }

    private void Record(string what) => _history.Add($"{SecondsSinceStart()} s {what}");

    private string SecondsSinceStart() => _sinceStart.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture);

    // Tells a server that waits from one that is slow.
    private string DescribeServer()
    {
        try
        {
            Process.Refresh();
            return ComputerState.Describe(Process);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            return "has ended";
        }
    }

    // Kept as it comes, because a server that does not end never ends its standard error either.
    private async Task<string> ReadStandardErrorAsync()
    {
        char[] buffer = new char[4096];
        try
        {
            for (int count; (count = await Process.StandardError.ReadAsync(buffer, _cancellationToken)) > 0;)
            {
                lock (_standardError)
                {
                    _standardError.Append(buffer, 0, count);
                }
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException)
        {
            // The test is over, or given up, which it reports itself.
        }

        return StandardErrorSoFar();
    }

    private string StandardErrorSoFar()
    {
        lock (_standardError)
        {
            return _standardError.ToString();
        }
    }
}
