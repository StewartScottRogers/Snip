using System.Text;
using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.UnitTests.Colours;

/// <summary>Tests <see cref="HyperlinkPath"/>, <see cref="HyperlinkEnvironment"/> and <see cref="HyperlinkOutput"/> against rg 16.0.0.</summary>
[TestClass]
public sealed class HyperlinkPathTests
{
    [TestMethod]
    [DataRow(@"C:\Users\Stewart Rogers\sub dir\a b%.txt", "/C:/Users/Stewart%20Rogers/sub%20dir/a%20b%25.txt")]
    [DataRow(@"\\?\C:\T\a.txt", "/C:/T/a.txt")]
    [DataRow(@"\\?\UNC\server\share\a.txt", "//server/share/a.txt")]
    public void Encode_OnWindows_WritesSlashesAndALeadingSlash(string path, string expected) =>
        Assert.AreEqual(expected, Encode(path, isWindows: true));

    [TestMethod]
    [DataRow("/T/x#é+!&=;,@$()[]'^`{}.txt", "/T/x%23é%2B%21%26%3D%3B%2C%40%24%28%29%5B%5D%27%5E%60%7B%7D.txt")]
    [DataRow(@"/T/a\b?c_d-e~f:g", "/T/a%5Cb%3Fc_d-e~f:g")]
    public void Encode_ElsewhereKeepsUnreservedAndNonAsciiBytes_PercentEncodesTheRest(string path, string expected) =>
        Assert.AreEqual(expected, Encode(path, isWindows: false));

    [TestMethod]
    [DataRow("C280C29BC29F", "%C2%80%C2%9B%C2%9F")]
    [DataRow("1B0A7F", "%1B%0A%7F")]
    [DataRow("9BA0FF", "%9B%A0%FF")]
    [DataRow("E2825F", "%E2%82_")]
    public void Encode_ControlsAndBytesThatAreNotUtf8_ArePercentEncoded(string path, string expected) =>
        Assert.AreEqual(expected, Encoding.UTF8.GetString(HyperlinkPath.Encode(Convert.FromHexString(path), isWindows: false)));

    [TestMethod]
    [DataRow("\u00a0\u00ad\u200d\u200e\u2028\u202e\ue000\ufeff\ufffd\U0001f600")]
    public void Encode_FormatAndOtherCharactersOutsideAscii_AreKept(string path) => Assert.AreEqual(path, Encode(path, isWindows: false));

    [TestMethod]
    [DataRow(true, "Ubu", "")]
    [DataRow(false, "Ubu", "wsl$/Ubu")]
    [DataRow(false, null, "")]
    public void WslPrefix_ReadsWslDistroNameOnlyOnUnix(bool isWindows, string? distribution, string expected) =>
        Assert.AreEqual(expected, HyperlinkEnvironment.WslPrefix(name => name == "WSL_DISTRO_NAME" ? distribution : null, isWindows));

    [TestMethod]
    [DataRow(null, "machine")]
    [DataRow("  my-host  \r\n", "my-host")]
    [DataRow(" \r\n", "machine")]
    public void Host_TrimsTheHostnameProgramsOutput_FallsBackToTheSystemsName(string? output, string expected) =>
        Assert.AreEqual(expected, HyperlinkEnvironment.Host(output, "machine"));

    [TestMethod]
    public void WriteStartAndEnd_WriteOsc8Sequences()
    {
        using MemoryStream output = new();
        HyperlinkOutput.WriteStart(output, "file:///a"u8);
        output.Write(HyperlinkOutput.End);
        Assert.AreEqual("\e]8;;file:///a\e\\\e]8;;\e\\", Encoding.UTF8.GetString(output.ToArray()));
    }

    private static string Encode(string path, bool isWindows) =>
        Encoding.UTF8.GetString(HyperlinkPath.Encode(Encoding.UTF8.GetBytes(path), isWindows));
}
