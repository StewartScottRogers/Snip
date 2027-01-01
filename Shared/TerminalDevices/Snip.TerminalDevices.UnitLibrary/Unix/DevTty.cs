using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.TerminalDevices.Unix;

/// <summary>The real terminal device, <c>/dev/tty</c> unless another was chosen, open for reading and writing.</summary>
/// <param name="path">The terminal device.</param>
[ExcludeFromCodeCoverage(Justification = "Reads and writes the real controlling terminal; UnixTerminalDeviceTests use a fake.")]
internal sealed class DevTty(string path) : ITtyStream
{
    private const int DescriptorsInSet = 1024;
    private const int BitsPerWord = 32;
    private const int InterruptedSystemCall = 4;

    // Shared for reading and writing, so .NET does not lock the terminal; unbuffered, so select sees every byte unread.
    private readonly FileStream stream = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, bufferSize: 0);

    /// <inheritdoc/>
    public bool WaitReadable(TimeSpan timeout)
    {
        int descriptor = (int)stream.SafeFileHandle.DangerousGetHandle();
        if (descriptor >= DescriptorsInSet)
        {
            return true; // Beyond the reach of select: the read blocks, as fzf's does.
        }

        uint[] readable = new uint[DescriptorsInSet / BitsPerWord];
        readable[descriptor / BitsPerWord] = 1u << (descriptor % BitsPerWord);
        TimeValue wait = new() { Seconds = (nint)timeout.Ticks / (nint)TimeSpan.TicksPerSecond, Microseconds = (nint)(timeout.Ticks % TimeSpan.TicksPerSecond / TimeSpan.TicksPerMicrosecond) };
        int ready = Select(descriptor + 1, readable, 0, 0, ref wait);

        // After any failure but an interrupted wait the read goes ahead, and reports what is wrong.
        return ready > 0 || (ready < 0 && Marshal.GetLastPInvokeError() != InterruptedSystemCall);
    }

    /// <inheritdoc/>
    public int Read(Span<byte> buffer) => stream.Read(buffer);

    /// <inheritdoc/>
    public void Write(ReadOnlySpan<byte> bytes) => stream.Write(bytes);

    /// <inheritdoc/>
    public void Dispose() => stream.Dispose();

    /// <inheritdoc/>
    public int ReadPixelHeight() => WindowSizeRequest.ReadPixelHeight((int)stream.SafeFileHandle.DangerousGetHandle());

    /// <summary>
    /// <c>select</c>, as fzf waits. Not <c>poll</c>, which macOS does not support on <c>/dev/tty</c>. Its set of 1024
    /// bits has one layout on little-endian Linux and macOS.
    /// </summary>
    [DllImport("libc", EntryPoint = "select", SetLastError = true)]
    private static extern int Select(int descriptorCount, [In, Out] uint[] readable, nint writable, nint exceptional, ref TimeValue timeout);

    /// <summary><c>struct timeval</c>. macOS's microseconds are 32 bits followed by padding, which reads the same on a little-endian processor.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct TimeValue
    {
        public nint Seconds;
        public nint Microseconds;
    }
}
