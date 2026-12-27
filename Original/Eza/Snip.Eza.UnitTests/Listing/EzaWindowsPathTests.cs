namespace Snip.Eza.Listing;

/// <summary>Pins the Windows paths <c>snip list --absolute</c> prints, as measured on eza 0.23.5.</summary>
[TestClass]
public sealed class EzaWindowsPathTests
{
    private const string WorkingDirectory = @"Z:\h\fx";

    [TestMethod]
    [DataRow(@"shop", @"Z:\h\fx\shop")]
    [DataRow(@"shop.", @"Z:\h\fx\shop.")]
    [DataRow(@"shop..", @"Z:\h\fx\shop..")]
    [DataRow(@"shop/a.csv ", @"Z:\h\fx\shop\a.csv ")]
    [DataRow(@"shop./sub", @"Z:\h\fx\shop.\sub")]
    [DataRow(@".\shop\.\a.csv", @"Z:\h\fx\shop\a.csv")]
    [DataRow(@"shop.\..\shop ", @"Z:\h\fx\shop ")]
    [DataRow(@"shop/", @"Z:\h\fx\shop")]
    [DataRow(@".", @"Z:\h\fx")]
    [DataRow(@"..", @"Z:\h")]
    [DataRow(@"..\..\..\..", @"Z:\")]
    [DataRow(@"\Windows", @"Z:\Windows")]
    [DataRow(@"/Windows/Web.", @"Z:\Windows\Web.")]
    [DataRow(@"C:", @"C:")]
    [DataRow(@"C:.", @"C:")]
    [DataRow(@"C:..", @"C:..")]
    [DataRow(@"z:shop", @"z:shop")]
    [DataRow(@"Z:shop\..\shop", @"Z:shop")]
    [DataRow(@"Z:shop\..\..", @"Z:..")]
    [DataRow(@"C:\", @"C:\")]
    [DataRow(@"c:/windows/web", @"c:\windows\web")]
    [DataRow(@"C:\Windows\..\Windows\.\Web\", @"C:\Windows\Web")]
    [DataRow(@"C:\\Windows\\Web", @"C:\Windows\Web")]
    [DataRow(@"C:\..\..\Windows", @"C:\Windows")]
    [DataRow(@"\\localhost\C$", @"\\localhost\C$\")]
    [DataRow(@"\\localhost\C$\", @"\\localhost\C$\")]
    [DataRow(@"\\localhost\C$\..\..", @"\\localhost\C$\")]
    [DataRow(@"\\localhost\C$\Windows\Web.", @"\\localhost\C$\Windows\Web.")]
    [DataRow(@"//localhost/C$/Windows/Web", @"//localhost/C$\Windows\Web")]
    [DataRow(@"//localhost//C$//Windows", @"Z:\localhost\C$\Windows")]
    [DataRow(@"//localhost", @"Z:\localhost")]
    [DataRow(@"\\\localhost", @"Z:\localhost")]
    [DataRow(@"\\localhost\", @"Z:\localhost")]
    [DataRow(@"\\.\C:\Windows\Web", @"\\.\C:\Windows\Web")]
    [DataRow(@"//./C:/Windows", @"//./C:\Windows")]
    [DataRow(@"\\?\C:\Windows\Web", @"\\?\C:\Windows\Web")]
    [DataRow(@"\\?\UNC\localhost\C$\Windows", @"\\?\UNC\localhost\C$\Windows")]
    public void Absolute_Path_PrintsItAsEzaDoes(string path, string expected)
    {
        Assert.AreEqual(expected, EzaWindowsPath.Absolute(path, WorkingDirectory));
    }

    [TestMethod]
    public void Absolute_RelativePathBelowANetworkShare_StartsWithTheShare()
    {
        Assert.AreEqual(@"\\localhost\C$\h\x", EzaWindowsPath.Absolute("x", @"\\localhost\C$\h"));
        Assert.AreEqual(@"\\localhost\C$\x", EzaWindowsPath.Absolute(@"\x", @"\\localhost\C$\h"));
    }

    [TestMethod]
    [DataRow(@"C:\Windows\Web", @"\\?\C:\Windows\Web")]
    [DataRow(@"x", @"\\?\x")]
    [DataRow(@"c:\Windows", @"\\?\C:\Windows")]
    [DataRow(@"C:\Windows\", @"\\?\C:\Windows")]
    [DataRow(@"C:\", @"\\?\C:\")]
    [DataRow(@"\\?\c:\windows", @"\\?\C:\windows")]
    [DataRow(@"\\.\C:\Windows", @"\\?\C:\Windows")]
    [DataRow(@"\\.\C:\", @"\\?\C:\")]
    [DataRow(@"\\localhost\C$", @"\\?\UNC\localhost\C$")]
    [DataRow(@"\\localhost\C$\", @"\\?\UNC\localhost\C$")]
    [DataRow(@"\\localhost\C$\Windows", @"\\?\UNC\localhost\C$\Windows")]
    [DataRow(@"\\?\UNC\localhost\C$\Windows", @"\\?\UNC\localhost\C$\Windows")]
    public void Verbatim_FullPath_PutsItBehindTheExtendedPrefix(string path, string expected)
    {
        Assert.AreEqual(expected, EzaWindowsPath.Verbatim(path));
    }
}
