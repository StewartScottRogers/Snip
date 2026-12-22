using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.StandardStreams;

/// <summary>
/// Standard output on Windows when it is a pipe. The stream of <see cref="Console"/> writes to it in the same way, but says
/// nothing when its reader has gone.
/// </summary>
/// <param name="handle">The pipe's handle.</param>
[ExcludeFromCodeCoverage(Justification = "Writes to the real standard output; DescriptorStreamTests use a fake.")]
internal sealed class WindowsOutputPipe(nint handle) : IStandardDescriptor
{
    private const int StandardOutput = -11;
    private const uint Pipe = 3;
    private const int PipeEnded = 109;
    private const int PipeClosing = 232;

    private SpinWait waiting;

    /// <summary>Finds the pipe standard output is.</summary>
    /// <returns>The pipe, or <see langword="null"/> when standard output is something else or nothing.</returns>
    public static WindowsOutputPipe? Find()
    {
        nint handle = GetStdHandle(StandardOutput);
        return GetFileType(handle) == Pipe ? new WindowsOutputPipe(handle) : null;
    }

    /// <inheritdoc/>
    public int? Read(Span<byte> buffer) => throw new NotSupportedException();

    /// <inheritdoc/>
    public int Write(ReadOnlySpan<byte> bytes)
    {
        if (WriteFile(handle, ref MemoryMarshal.GetReference(bytes), bytes.Length, out int written, 0) == 0)
        {
            int error = Marshal.GetLastPInvokeError();
            string message = Marshal.GetPInvokeErrorMessage(error);
            throw error is PipeEnded or PipeClosing ? new OutputPipeClosedException(message) : new IOException(message, error);
        }

        if (written == 0)
        {
            // The pipe is full and was set not to wait.
            waiting.SpinOnce();
        }

        return written;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern nint GetStdHandle(int which);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetFileType(nint handle);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern int WriteFile(nint handle, ref byte bytes, int count, out int written, nint overlapped);
}
