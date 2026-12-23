using System.Runtime.InteropServices;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaFileErrorTests
{
    [TestMethod]
    public void Line_WindowsHResult_UsesItsWin32Code()
    {
        string line = EzaFileError.Line("nosuch", new FileNotFoundException(), windows: true);

        Assert.AreEqual($"\"nosuch\": {Marshal.GetPInvokeErrorMessage(2)} (os error 2)\n", line);
    }

    [TestMethod]
    public void Line_WindowsOtherHResult_UsesItWhole()
    {
        IOException exception = new("odd", 77);

        string line = EzaFileError.Line("x", exception, windows: true);

        Assert.AreEqual($"\"x\": {Marshal.GetPInvokeErrorMessage(77)} (os error 77)\n", line);
    }

    [TestMethod]
    [DataRow(typeof(FileNotFoundException), 2)]
    [DataRow(typeof(DirectoryNotFoundException), 2)]
    [DataRow(typeof(UnauthorizedAccessException), 13)]
    public void Line_UnixException_UsesItsErrno(Type exceptionType, int code)
    {
        Exception exception = (Exception)Activator.CreateInstance(exceptionType)!;

        string line = EzaFileError.Line("x", exception, windows: false);

        Assert.AreEqual($"\"x\": {Marshal.GetPInvokeErrorMessage(code)} (os error {code})\n", line);
    }

    [TestMethod]
    public void Describe_UnixDenialWithACause_UsesTheCausesErrno()
    {
        UnauthorizedAccessException exception = new("denied", new IOException("Operation not permitted", 1));

        Assert.AreEqual($"{Marshal.GetPInvokeErrorMessage(1)} (os error 1)", EzaFileError.Describe(exception, windows: false));
    }

    [TestMethod]
    public void Line_UnixIOException_UsesTheErrnoItCarries()
    {
        string line = EzaFileError.Line("x", new IOException("loop", 40), windows: false);

        Assert.AreEqual($"\"x\": {Marshal.GetPInvokeErrorMessage(40)} (os error 40)\n", line);
    }
}
