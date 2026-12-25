using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>
/// Files on Linux and macOS, reached by the bytes of their path (ADR-0297) through the .NET runtime's own wrappers of
/// <c>stat</c> and <c>open</c>, which are the same on every Unix (as ADR-0014).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS, where UnixViewedFilesTests run it; coverage is measured on Windows only.")]
internal sealed class UnixViewedFiles : IViewedFiles
{
    private const string Runtime = "libSystem.Native";

    // The runtime's FileStatus is under 128 bytes; its second field is st_mode.
    private const int StatusLength = 256;
    private const int ModeOffset = 4;
    private const int TypeMask = 0xF000;
    private const int RegularType = 0x8000;

    // The runtime's own number for O_CLOEXEC; reading only is 0.
    private const int CloseOnExec = 0x10;

    /// <inheritdoc/>
    public ViewedFileOpening Open(string path)
    {
        // The C library would take the path to end at a NUL, and so open another file.
        if (path.Contains('\0'))
        {
            return new ViewedFileOpening(null, $"stat {path}: invalid argument");
        }

        byte[] bytes = PathBytes.NullTerminated(path);
        byte[] status = new byte[StatusLength];
        if (ReadStatus(bytes, status) != 0)
        {
            return Failure("stat", path);
        }

        // The runtime writes the status in the machine's byte order, which is little-endian wherever .NET runs Snip.
        if ((BinaryPrimitives.ReadInt32LittleEndian(status.AsSpan(ModeOffset)) & TypeMask) != RegularType)
        {
            return ViewedFileOpening.NotRegular;
        }

        nint descriptor = OpenDescriptor(bytes, CloseOnExec, 0);
        return descriptor < 0
            ? Failure("open", path)
            : new ViewedFileOpening(new FileStream(new SafeFileHandle(descriptor, ownsHandle: true), FileAccess.Read, bufferSize: 0), null);
    }

    /// <inheritdoc/>
    public string ReasonOf(Exception failure)
    {
        int number = (failure.InnerException ?? failure).HResult;
        return number > 0 ? ReasonOf(number) : "input/output error";
    }

    private static ViewedFileOpening Failure(string operation, string path) =>
        new(null, $"{operation} {path}: {ReasonOf(Marshal.GetLastPInvokeError())}");

    // Go words the system's text in lower case.
    private static string ReasonOf(int error)
    {
        string reason = Marshal.GetPInvokeErrorMessage(error);
        return char.ToLowerInvariant(reason[0]) + reason[1..];
    }

    [DllImport(Runtime, EntryPoint = "SystemNative_Stat", SetLastError = true)]
    private static extern int ReadStatus(byte[] path, [Out] byte[] status);

    [DllImport(Runtime, EntryPoint = "SystemNative_Open", SetLastError = true)]
    private static extern nint OpenDescriptor(byte[] path, int flags, int mode);
}
