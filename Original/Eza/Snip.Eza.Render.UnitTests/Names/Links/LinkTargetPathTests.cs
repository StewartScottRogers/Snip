using Snip.Eza.Render.Names.Links;

namespace Snip.Eza.Render.UnitTests.Names.Links;

[TestClass]
public sealed class LinkTargetPathTests
{
    [TestMethod]
    [DataRow("a.txt", null, "/", "a.txt")]
    [DataRow("sub/in.txt", "sub", "/", "in.txt")]
    [DataRow("sub//./s2///in.txt", "sub//./s2", "/", "in.txt")]
    [DataRow("./sub/../sub/s2/in.txt", "./sub/../sub/s2", "/", "in.txt")]
    [DataRow("./a.txt", ".", "/", "a.txt")]
    [DataRow("../bl165fix/a.txt", "../bl165fix", "/", "a.txt")]
    [DataRow("sub/", null, "/", "sub")]
    [DataRow("sub/.", null, "/", "sub")]
    [DataRow("sub/./", null, "/", "sub")]
    [DataRow("sub/s2/..", "sub/s2", "/", "..")]
    [DataRow("..", null, "/", "..")]
    [DataRow(".", null, "/", ".")]
    [DataRow("./", null, "/", ".")]
    [DataRow(".hidden", null, "/", ".hidden")]
    [DataRow("/", null, "/", "/")]
    [DataRow("/home", "/", "", "home")]
    [DataRow("//home", "/", "", "home")]
    [DataRow("/home/", "/", "", "home")]
    [DataRow("/dev/null", "/dev", "/", "null")]
    [DataRow(@"sub\in.txt", null, "/", @"sub\in.txt")]
    [DataRow("C:/x", "C:", "/", "x")]
    [DataRow("", null, "/", "")]
    public void Split_Unix_MatchesEzaOnLinux(string path, string? directory, string separator, string name)
    {
        LinkTargetParts parts = LinkTargetPath.Split(path, LinkPathFlavour.Unix);

        Assert.AreEqual(new LinkTargetParts(directory, separator, name), parts);
    }

    [TestMethod]
    [DataRow(@"a.txt", null, @"\", "a.txt")]
    [DataRow(@"sub\in.txt", "sub", @"\", "in.txt")]
    [DataRow(@"sub\s2\in.txt", @"sub\s2", @"\", "in.txt")]
    [DataRow("sub/s2/in.txt", "sub/s2", @"\", "in.txt")]
    [DataRow(@"sub\.\s2\", "sub", @"\", "s2")]
    [DataRow(@"C:\", null, @"\", @"\")]
    [DataRow(@"C:\Windows", @"C:\", @"\", "Windows")]
    [DataRow(@"C:\Windows\.", @"C:\", @"\", "Windows")]
    [DataRow(@"\Windows", @"\", "", "Windows")]
    [DataRow("C:", null, @"\", "C:")]
    [DataRow(@"C:\Users\A B\x\a.txt", @"C:\Users\A B\x", @"\", "a.txt")]
    public void Split_Windows_MatchesEzaOnWindows(string path, string? directory, string separator, string name)
    {
        LinkTargetParts parts = LinkTargetPath.Split(path, LinkPathFlavour.Windows);

        Assert.AreEqual(new LinkTargetParts(directory, separator, name), parts);
    }

    [TestMethod]
    [DataRow(@"\\?\C:\Windows", LinkPathFlavour.Windows, @"C:\Windows")]
    [DataRow(@"\\?\C:\nothing\x", LinkPathFlavour.Windows, @"C:\nothing\x")]
    [DataRow(@"\\?\C:\Windows", LinkPathFlavour.Unix, @"\\?\C:\Windows")]
    [DataRow(@"\\?\UNC\server\share", LinkPathFlavour.Windows, @"\\?\UNC\server\share")]
    [DataRow(@"\\?\C", LinkPathFlavour.Windows, @"\\?\C")]
    [DataRow(@"C:\Windows", LinkPathFlavour.Windows, @"C:\Windows")]
    public void WithoutVerbatimPrefix_DropsItBeforeAWindowsDriveOnly(string path, LinkPathFlavour flavour, string expected)
    {
        Assert.AreEqual(expected, LinkTargetPath.WithoutVerbatimPrefix(path, flavour));
    }

    [TestMethod]
    public void Split_NullPath_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkTargetPath.Split(null!, LinkPathFlavour.Unix));
    }

    [TestMethod]
    public void WithoutVerbatimPrefix_NullPath_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkTargetPath.WithoutVerbatimPrefix(null!, LinkPathFlavour.Windows));
    }
}
