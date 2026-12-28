using System.Runtime.InteropServices;
using Snip.TerminalDevices.Unix;

namespace Snip.TerminalDevices.IntegrationTests;

/// <summary>The <c>TIOCGWINSZ</c> request made of a real pseudo-terminal, whose size the test sets first.</summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class WindowSizeRequestTests
{
    private const int ReadAndWrite = 2;

    [TestMethod]
    [DataRow(0)]
    [DataRow(480)]
    [DataRow(65535)]
    public void ReadPixelHeight_OfAPseudoTerminal_IsTheHeightItWasGiven(int pixelHeight)
    {
        int master = OpenMaster(ReadAndWrite);
        Assert.IsGreaterThanOrEqualTo(0, master);
        try
        {
            Assert.AreEqual(0, Grant(master));
            Assert.AreEqual(0, Unlock(master));
            using FileStream terminal = new(Marshal.PtrToStringUTF8(NameOf(master))!, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, bufferSize: 0);
            int descriptor = (int)terminal.SafeFileHandle.DangerousGetHandle();
            SetSize(descriptor, new WindowSize { Rows = 24, Columns = 80, PixelWidth = 640, PixelHeight = (ushort)pixelHeight });

            Assert.AreEqual(pixelHeight, WindowSizeRequest.ReadPixelHeight(descriptor));
        }
        finally
        {
            Close(master);
        }
    }

    [TestMethod]
    public void ReadPixelHeight_OfNoTerminal_IsZero()
    {
        using FileStream nothing = File.OpenRead("/dev/null");

        Assert.AreEqual(0, WindowSizeRequest.ReadPixelHeight((int)nothing.SafeFileHandle.DangerousGetHandle()));
    }

    private static void SetSize(int descriptor, WindowSize size)
    {
        // TIOCSWINSZ. ioctl is variadic: see WindowSizeRequest for the six arguments of nothing on arm64 macOS.
        int result;
        if (!OperatingSystem.IsMacOS())
        {
            result = Ioctl(descriptor, 0x5414, ref size);
        }
        else if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
        {
            result = IoctlWithAPointerOnTheStack(descriptor, 0x80087467, 0, 0, 0, 0, 0, 0, ref size);
        }
        else
        {
            result = Ioctl(descriptor, 0x80087467, ref size);
        }

        Assert.AreEqual(0, result);
    }

    [DllImport("libc", EntryPoint = "posix_openpt")]
    private static extern int OpenMaster(int flags);

    [DllImport("libc", EntryPoint = "grantpt")]
    private static extern int Grant(int master);

    [DllImport("libc", EntryPoint = "unlockpt")]
    private static extern int Unlock(int master);

    [DllImport("libc", EntryPoint = "ptsname")]
    private static extern nint NameOf(int master);

    [DllImport("libc", EntryPoint = "close")]
    private static extern int Close(int descriptor);

    [DllImport("libc", EntryPoint = "ioctl")]
    private static extern int Ioctl(int descriptor, nuint request, ref WindowSize size);

    [DllImport("libc", EntryPoint = "ioctl")]
    private static extern int IoctlWithAPointerOnTheStack(int descriptor, nuint request, nint third, nint fourth, nint fifth, nint sixth, nint seventh, nint eighth, ref WindowSize size);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowSize
    {
        public ushort Rows;
        public ushort Columns;
        public ushort PixelWidth;
        public ushort PixelHeight;
    }
}
