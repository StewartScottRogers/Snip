using System.Diagnostics;
using System.Globalization;

namespace Snip.Mcp;

/// <summary>
/// Says what a worker that did not end was doing. Only a Mac shows some of its faults and only CI has one here, so what a
/// failing test writes is all there is to go by.
/// </summary>
internal static class WorkerState
{
    /// <summary>Describes a running process: its processor time and, on macOS, its state, memory and the stacks of its threads.</summary>
    /// <param name="worker">The process, which runs on.</param>
    /// <returns>The description.</returns>
    public static async Task<string> DescribeAsync(Process worker)
    {
        worker.Refresh();
        string description = string.Create(CultureInfo.InvariantCulture, $"It had used {worker.TotalProcessorTime.TotalSeconds:F1} s of processor time.");
        if (!OperatingSystem.IsMacOS())
        {
            return description;
        }

        string id = worker.Id.ToString(CultureInfo.InvariantCulture);
        string state = await RunAsync("ps", "-o", "pid,stat,time,rss,vsz", "-p", id);
        string threads = await RunAsync("ps", "-M", "-p", id);

        // Through sudo, which the runner gives without a password, because macOS refuses to look into the runtime otherwise.
        string stacks = await RunAsync("sudo", "-n", "/usr/bin/sample", id, "3", "-mayDie", "-file", "/dev/stdout");
        return $"{description}\n{state}\n{threads}\n{stacks}";
    }

    private static async Task<string> RunAsync(string program, params string[] arguments)
    {
        using CancellationTokenSource limit = new(TimeSpan.FromSeconds(60));
        ProcessStartInfo start = new(program, arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
        using Process process = Process.Start(start)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync(limit.Token);
        Task<string> error = process.StandardError.ReadToEndAsync(limit.Token);
        await process.WaitForExitAsync(limit.Token);
        return $"$ {program} {string.Join(' ', arguments)}\n{await output}{await error}";
    }
}
