using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Snip.Mcp;

/// <summary>
/// This same program, started once more for one tool call. It is the only program the server starts, and nothing a client sends
/// is on its command line (ADR-0213, ADR-0353).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts a real process; Snip.Mcp.IntegrationTests runs it.")]
internal sealed class CallWorkerProcess : ICallWorker
{
    /// <summary>The argument that makes this program a worker.</summary>
    internal const string WorkerArgument = "answer-one-tool-call";

    // The runtime sizes its youngest generation by the processor's cache when a process starts, not by the limit the worker gets
    // later. On a processor with a large cache, garbage alone passed a small limit. Both, because a size the user
    // set is not held to the maximum.
    private static readonly string[] s_youngestGenerationVariables = ["DOTNET_GCgen0size", "DOTNET_GCgen0MaxBudget"];

    // Half of the smallest share, in the hexadecimal the runtime reads.
    private static readonly string s_youngestGenerationSize = (CallMemoryBudget.MinimumShare / 2).ToString("X", CultureInfo.InvariantCulture);

    // Has the collector break at the first allocation it cannot make (ADR-0577).
    private const string BreakOnOutOfMemoryVariable = "DOTNET_GCBreakOnOOM";

    // Keeps the runtime of macOS off breakpoints, where it otherwise takes the collector's breakpoint before the signal that
    // ends the worker can, and the worker did not end (ADR-0580). No other system reads it.
    private const string MachExceptionModeVariable = "PAL_MachExceptionMode";

    // The runtime's MachException_SuppressDebugging.
    private const string NoBreakpointExceptions = "2";

    // Every variable Start sets for the worker alone.
    private static readonly string[] s_workerVariables = [.. s_youngestGenerationVariables, BreakOnOutOfMemoryVariable, MachExceptionModeVariable];

    private readonly Process _process;

    private CallWorkerProcess(Process process)
    {
        _process = process;

        // A runtime that dies writes why, at length. Nobody reads it, but a full pipe would keep the process alive. On a thread
        // of its own, because the read blocks on Windows.
        new Thread(DiscardErrorOutput) { IsBackground = true }.Start();
    }

    /// <inheritdoc/>
    public Stream Input => _process.StandardInput.BaseStream;

    /// <inheritdoc/>
    public Stream Output => _process.StandardOutput.BaseStream;

    /// <inheritdoc/>
    public bool HasEnded => _process.HasExited;

    /// <inheritdoc/>
    public TimeSpan ProcessorTime
    {
        get
        {
            try
            {
                _process.Refresh();
                return _process.TotalProcessorTime;
            }
            catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
            {
                // It has ended, and its answer or the error for it is on its way.
                return TimeSpan.Zero;
            }
        }
    }

    /// <summary>Starts a worker, which waits for its call.</summary>
    /// <returns>The worker.</returns>
    /// <exception cref="System.ComponentModel.Win32Exception">The operating system refused.</exception>
    public static ICallWorker Start()
    {
        string program = Environment.ProcessPath!;

        // Built to run on an installed runtime and started as "dotnet Snip.Mcp.dll", the process is dotnet's.
        bool isRunByDotnet = Path.GetFileNameWithoutExtension(program).Equals("dotnet", StringComparison.OrdinalIgnoreCase);
        List<string> arguments = isRunByDotnet ? [Environment.GetCommandLineArgs()[0], WorkerArgument] : [WorkerArgument];
        foreach (string variable in s_workerVariables)
        {
            if (Environment.GetEnvironmentVariable(variable) is { } usersValue)
            {
                arguments.Add($"{variable}={usersValue}");
            }
        }

        ProcessStartInfo start = new(program, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        foreach (string variable in s_youngestGenerationVariables)
        {
            start.Environment[variable] = s_youngestGenerationSize;
        }

        start.Environment[BreakOnOutOfMemoryVariable] = "1";
        start.Environment[MachExceptionModeVariable] = NoBreakpointExceptions;

        return new CallWorkerProcess(Process.Start(start)!);
    }

    /// <summary>Gives this worker the environment the server has, so that a command that prints it does not show the worker's settings.</summary>
    /// <param name="workerArguments">The arguments <see cref="Start"/> gave this process.</param>
    public static void RestoreEnvironment(string[] workerArguments)
    {
        foreach (string variable in s_workerVariables)
        {
            string prefix = $"{variable}=";
            string? setting = Array.Find(workerArguments, argument => argument.StartsWith(prefix, StringComparison.Ordinal));
            Environment.SetEnvironmentVariable(variable, setting?[prefix.Length..]);
        }
    }

    /// <inheritdoc/>
    public int WaitForExit()
    {
        _process.WaitForExit();
        return _process.ExitCode;
    }

    /// <inheritdoc/>
    public void End()
    {
        _process.Kill();
        _process.WaitForExit();
    }

    /// <inheritdoc/>
    public void Dispose() => _process.Dispose();

    private void DiscardErrorOutput()
    {
        try
        {
            _process.StandardError.BaseStream.CopyTo(Stream.Null);
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The call is over and the process disposed.
        }
    }
}
