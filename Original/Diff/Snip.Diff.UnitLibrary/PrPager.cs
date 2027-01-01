using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Snip.Diff;

/// <summary>Runs the real <c>pr</c>, with no shell: its arguments are <c>-h</c> and the title.</summary>
[ExcludeFromCodeCoverage(Justification = "Starts a real child process; Snip.Conformance.Diff.IntegrationTests run it.")]
internal sealed class PrPager : IDiffPager
{
    public IDiffPagerRun Start(string program, string title, Action<byte[], int> output, Action<string> error, CancellationToken cancellation)
    {
        ProcessStartInfo start = new(program)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("-h");
        start.ArgumentList.Add(title);
        return new Run(Process.Start(start)!, output, error, cancellation);
    }

    [ExcludeFromCodeCoverage(Justification = "Writes to, reads from and stops a real child process.")]
    private sealed class Run : IDiffPagerRun
    {
        private readonly Process process;
        private readonly Action<string> error;
        private readonly CancellationToken cancellation;
        private readonly CancellationTokenRegistration stopping;
        private readonly Task copied;
        private readonly Task<string> complaints;

        public Run(Process process, Action<byte[], int> output, Action<string> error, CancellationToken cancellation)
        {
            this.process = process;
            this.error = error;
            this.cancellation = cancellation;

            // Stopping the program breaks the pipe a write may be waiting on.
            stopping = cancellation.Register(Stop);
            copied = Task.Factory.StartNew(() => Copy(output), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            complaints = process.StandardError.ReadToEndAsync(CancellationToken.None);
        }

        public void Write(ReadOnlySpan<byte> bytes)
        {
            try
            {
                process.StandardInput.BaseStream.Write(bytes);
            }
            catch (IOException)
            {
                // It reads no more; its exit status says whether that is a failure.
            }

            cancellation.ThrowIfCancellationRequested();
        }

        public int Finish()
        {
            try
            {
                process.StandardInput.Close();
            }
            catch (IOException)
            {
            }

            copied.WaitAsync(cancellation).GetAwaiter().GetResult();
            process.WaitForExitAsync(cancellation).GetAwaiter().GetResult();
            string complaint = complaints.GetAwaiter().GetResult();
            if (complaint.Length > 0)
            {
                error(complaint);
            }

            cancellation.ThrowIfCancellationRequested();
            return process.ExitCode;
        }

        public void Dispose()
        {
            stopping.Dispose();
            if (!process.HasExited)
            {
                Stop();
            }

            process.Dispose();
        }

        private void Copy(Action<byte[], int> output)
        {
            byte[] block = new byte[65536];
            try
            {
                int read;
                while ((read = process.StandardOutput.BaseStream.Read(block)) > 0)
                {
                    output(block, read);
                }
            }
            catch
            {
                // Nothing takes the output any more: the program must not wait for it to be read.
                Stop();
                throw;
            }
        }

        private void Stop()
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
            }
        }
    }
}
