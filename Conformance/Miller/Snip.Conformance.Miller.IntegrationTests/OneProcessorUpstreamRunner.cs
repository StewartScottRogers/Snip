using System.Diagnostics;
using System.Globalization;

namespace Snip.Conformance.Miller;

/// <summary>
/// Runs the upstream program on one processor, and every other program as it is given. mlr 6.24.0 gives one answer on one processor where on more it gives
/// now one, now another: which of two files it cannot open it names, and how far <c>seqgen</c> counts once <c>head</c> is done (ADR-0576).
/// </summary>
/// <remarks>
/// On Linux the upstream is started by <c>taskset</c>. On Windows this process takes one processor while it starts the upstream, which inherits it, so a test
/// that uses this runner does not run beside others. macOS has neither: the upstream runs as it is given there.
/// </remarks>
/// <param name="upstreamExecutablePath">The upstream program.</param>
/// <param name="runner">Runs the programs.</param>
internal sealed class OneProcessorUpstreamRunner(string upstreamExecutablePath, IProcessRunner runner) : IProcessRunner
{
    /// <inheritdoc />
    public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        if (command.ExecutablePath != upstreamExecutablePath)
        {
            return runner.RunAsync(command, cancellation);
        }

        if (OperatingSystem.IsLinux())
        {
            using Process self = Process.GetCurrentProcess();
            string mask = "0x" + LowestProcessor(self.ProcessorAffinity).ToString("x", CultureInfo.InvariantCulture);
            return runner.RunAsync(command with { ExecutablePath = "/usr/bin/taskset", Arguments = [mask, command.ExecutablePath, .. command.Arguments] }, cancellation);
        }

        if (OperatingSystem.IsWindows())
        {
            using Process self = Process.GetCurrentProcess();
            nint all = self.ProcessorAffinity;
            self.ProcessorAffinity = LowestProcessor(all);
            try
            {
                // The program has started when the call gives its task.
                return runner.RunAsync(command, cancellation);
            }
            finally
            {
                self.ProcessorAffinity = all;
            }
        }

        return runner.RunAsync(command, cancellation);
    }

    private static nint LowestProcessor(nint processors) => processors & -processors;
}
