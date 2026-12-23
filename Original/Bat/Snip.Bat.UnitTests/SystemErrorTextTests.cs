using System.Runtime.InteropServices;

namespace Snip.Bat;

[TestClass]
public sealed class SystemErrorTextTests
{
    // .NET keeps Windows' number in the Win32 facility, and errno as it is.
    [TestMethod]
    [DataRow(true, unchecked((int)0x800700B7), 183)]
    [DataRow(false, 17, 17)]
    public void Of_NumberedError_GivesTheSystemsMessageAndItsNumber(bool windows, int hresult, int number)
    {
        string text = SystemErrorText.Of(new IOException("dotnet's own words", hresult), windows);

        Assert.AreEqual($"{Marshal.GetPInvokeErrorMessage(number)} (os error {number})", text);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Of_ErrorWithoutANumber_GivesItsMessage(bool windows)
    {
        Assert.AreEqual("disk on fire", SystemErrorText.Of(new IOException("disk on fire"), windows));
    }
}
