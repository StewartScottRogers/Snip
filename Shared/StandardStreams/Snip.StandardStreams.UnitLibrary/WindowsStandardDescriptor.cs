using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.StandardStreams;

/// <summary>
/// A real standard output on Windows, through kernel32. <see cref="Console"/>'s stream drops the error a gone reader gives, and a
/// <see cref="FileStream"/> keeps a file position of its own (ADR-0180).
/// </summary>
/// <param name="handle">The handle.</param>
[ExcludeFromCodeCoverage(Justification = "Writes to a real handle, on Windows only; RealDescriptorTests cover it there.")]
internal sealed class WindowsStandardDescriptor(nint handle) : IStandardDescriptor
{
    private const int StandardOutput = -11;
    private const int BrokenPipe = 109;
    private const int PipeIsBeingClosed = 232;
    private const int PipeType = 3;
    private const int FileNameInformation = 2;
    private static readonly TimeSpan LongestWaitForName = TimeSpan.FromSeconds(5);

    /// <summary>Finds the process's standard output.</summary>
    /// <returns>Standard output, or <see langword="null"/> when the process has none that can be written to.</returns>
    public static WindowsStandardDescriptor? FindOutput()
    {
        nint output = GetStdHandle(StandardOutput);

        // Writing nothing tells whether the handle can be written to, as Console asks it; a gone reader is for the first write to report.
        byte nothing = 0;
        bool isWritable = WriteFile(output, ref nothing, 0, out _, 0) || IsReaderGone(Marshal.GetLastPInvokeError());
        return isWritable ? new WindowsStandardDescriptor(output) : null;
    }

    /// <inheritdoc/>
    public int? Read(Span<byte> buffer) => throw new NotSupportedException();

    /// <inheritdoc/>
    public int Write(ReadOnlySpan<byte> bytes)
    {
        if (!WriteFile(handle, ref MemoryMarshal.GetReference(bytes), bytes.Length, out int written, 0))
        {
            int error = Marshal.GetLastPInvokeError();
            throw IsReaderGone(error) ? new OutputReaderGoneException() : new IOException(Marshal.GetPInvokeErrorMessage(error), error);
        }

        if (written == 0)
        {
            Thread.Yield(); // A full pipe that another process left non-blocking.
        }

        return written;
    }

    /// <inheritdoc/>
    public string? FindPipeName()
    {
        // Only a pipe: a file on a disk can have such a name too.
        if (GetFileType(handle) != PipeType)
        {
            return null;
        }

        // The system answers only after a read or write already waiting on the same open pipe, in whatever process, which may be never.
        // Nothing reads from the pipe MSYS gives as a terminal's output, so a pipe that does not answer is not one.
        byte[] information = new byte[WindowsPipeName.LongestInformation];
        bool isNamed = false;
        Thread query = new(() => isNamed = GetFileInformationByHandleEx(handle, FileNameInformation, information, information.Length)) { IsBackground = true };
        query.Start();
        return query.Join(LongestWaitForName) && isNamed ? WindowsPipeName.Read(information) : null;
    }

    private static bool IsReaderGone(int error) => error is BrokenPipe or PipeIsBeingClosed;

    [DllImport("kernel32.dll")]
    private static extern nint GetStdHandle(int standardHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WriteFile(nint handle, ref byte bytes, int count, out int written, nint overlapped);

    [DllImport("kernel32.dll")]
    private static extern int GetFileType(nint handle);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleEx(nint handle, int informationClass, [Out] byte[] information, int size);
}
