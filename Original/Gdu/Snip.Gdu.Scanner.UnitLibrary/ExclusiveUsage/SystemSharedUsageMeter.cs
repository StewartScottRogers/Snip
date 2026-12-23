using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using Snip.Gdu.Scanner.Unix;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>The meter of this machine's operating system, through its C library: glibc on Linux, or macOS's.</summary>
// Not measured: coverage is measured on Windows only, where this cannot run. What it fills is decoded by ExtentMapRequest
// and PrivateSizeReader, which are unit tested on every system; SystemSharedUsageMeterTests runs this one elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
public static class SystemSharedUsageMeter
{
    private const string LinuxLibrary = "libc.so.6";
    private const string MacLibrary = "/usr/lib/libSystem.B.dylib";

    /// <summary>Makes a meter for one scan.</summary>
    /// <returns>The meter, or <see langword="null"/> where gdu measures nothing (Windows) or this machine's structures are not known.</returns>
    public static ISharedUsageMeter? ForThisMachine()
    {
        LibcFileStatusReader? statuses = LibcFileStatusReader.ForThisMachine();
        if (statuses is null)
        {
            return null;
        }

        return new SharedUsageMeter(statuses, OperatingSystem.IsMacOS() ? new PrivateSizeReader(MacReadAttributes) : new ExtentMapReader(new LinuxCalls()));
    }

    private static byte[] NullTerminatedUtf8(string path)
    {
        byte[] bytes = new byte[Encoding.UTF8.GetByteCount(path) + 1];
        Encoding.UTF8.GetBytes(path, bytes);
        return bytes;
    }

    private static int MacReadAttributes(string path, byte[] request, byte[] answer)
    {
        // FSOPT_NOFOLLOW, and FSOPT_ATTR_CMN_EXTENDED for the bit set the private size is in.
        const uint Options = 0x01 | 0x20;
        return GetAttrList(NullTerminatedUtf8(path), request, answer, (nuint)answer.Length, Options) == 0 ? 0 : Marshal.GetLastPInvokeError();
    }

    private sealed class LinuxCalls : IExtentMapCalls
    {
        // _IOWR('f', 11, struct fiemap), whose size is that of its header.
        private const uint ReadExtentMap = 0xC020_660B;

        private const int NonBlocking = 0x800;
        private const int CloseOnExec = 0x8_0000;

        // O_NOFOLLOW is one of the flags 64-bit Arm numbers its own way.
        private static readonly int NoFollow = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? 0x8000 : 0x2_0000;

        public int Open(string path) => LinuxOpen(NullTerminatedUtf8(path), NonBlocking | CloseOnExec | NoFollow);

        public int ReadExtents(int descriptor, byte[] request) =>
            LinuxIoctl(descriptor, ReadExtentMap, request) == 0 ? 0 : Marshal.GetLastPInvokeError();

        public void Close(int descriptor) => _ = LinuxClose(descriptor);
    }

    // open and ioctl take variable arguments, which Linux passes as it does fixed ones on every 64-bit processor.
    [DllImport(LinuxLibrary, EntryPoint = "open")]
    private static extern int LinuxOpen(byte[] path, int flags);

    [DllImport(LinuxLibrary, EntryPoint = "ioctl", SetLastError = true)]
    private static extern int LinuxIoctl(int descriptor, nuint request, [In, Out] byte[] argument);

    [DllImport(LinuxLibrary, EntryPoint = "close")]
    private static extern int LinuxClose(int descriptor);

    [DllImport(MacLibrary, EntryPoint = "getattrlist", SetLastError = true)]
    private static extern int GetAttrList(byte[] path, byte[] request, [In, Out] byte[] answer, nuint answerLength, uint options);
}
