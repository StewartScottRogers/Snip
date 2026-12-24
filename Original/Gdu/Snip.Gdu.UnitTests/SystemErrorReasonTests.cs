using System.Runtime.InteropServices;

namespace Snip.Gdu;

[TestClass]
public sealed class SystemErrorReasonTests
{
    private const int NoSuchDeviceOrAddress = 6;

    [TestMethod]
    public void Of_FailureDotNetNames_IsGosTextOfEachSystem()
    {
        (Exception Failure, string OnWindows, string OnUnix)[] cases =
        [
            (new FileNotFoundException(), "The system cannot find the file specified.", "no such file or directory"),
            (new DirectoryNotFoundException(), "The system cannot find the path specified.", "no such file or directory"),
            (new UnauthorizedAccessException(), "Access is denied.", "permission denied"),
            (new UnauthorizedAccessException("x", new IOException("y", 13)), "Access is denied.", "permission denied"),
            (new ArgumentException("as told"), "The system cannot find the path specified.", "as told"),
            (new IOException("as told"), "as told", "as told"),
        ];

        foreach ((Exception failure, string onWindows, string onUnix) in cases)
        {
            Assert.AreEqual(onWindows, SystemErrorReason.Of(failure, windows: true));
            Assert.AreEqual(onUnix, SystemErrorReason.Of(failure, windows: false));
        }
    }

    [TestMethod]
    public void Of_FailureOnlyUnixNames_IsGosText()
    {
        Assert.AreEqual("operation not permitted", SystemErrorReason.Of(new UnauthorizedAccessException("x", new IOException("y", 1)), windows: false));
        Assert.AreEqual("file name too long", SystemErrorReason.Of(new PathTooLongException(), windows: false));
        Assert.AreEqual("file too large", SystemErrorReason.Of(new ArgumentOutOfRangeException(), windows: false));
    }

    [TestMethod]
    public void Of_NumberOfTheSystem_IsItsOwnText()
    {
        string text = Marshal.GetPInvokeErrorMessage(NoSuchDeviceOrAddress);

        Assert.AreEqual(text, SystemErrorReason.Of(new IOException("x", unchecked((int)0x80070000) | NoSuchDeviceOrAddress), windows: true));
        Assert.AreEqual(char.ToLowerInvariant(text[0]) + text[1..], SystemErrorReason.Of(new IOException("x", NoSuchDeviceOrAddress), windows: false));
    }
}
