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
    [DataRow(@"\\?\Volume{0a}\", null, @"\", @"\")]
    [DataRow(@"\\?\Volume{0a}\some\dir", @"\\?\Volume{0a}\some", @"\", "dir")]
    [DataRow(@"\\?\C:\t\..\t1", @"\\?\C:\t\..", @"\", "t1")]
    [DataRow(@"\\?\C:", null, @"\", @"\\?\C:")]
    public void Split_Windows_MatchesEzaOnWindows(string path, string? directory, string separator, string name)
    {
        LinkTargetParts parts = LinkTargetPath.Split(path, LinkPathFlavour.Windows);

        Assert.AreEqual(new LinkTargetParts(directory, separator, name), parts);
    }

    [TestMethod]
    public void Split_NullPath_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkTargetPath.Split(null!, LinkPathFlavour.Unix));
    }
}
