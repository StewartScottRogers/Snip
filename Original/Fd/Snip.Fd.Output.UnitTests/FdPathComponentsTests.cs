namespace Snip.Fd.Output;

/// <summary>Pins what fd 10.5.2 put in for a placeholder with <c>--path-separator +</c>, measured on Windows on 2026-12-24.</summary>
[TestClass]
public sealed class FdPathComponentsTests
{
    [TestMethod]
    [DataRow(".", ".")]
    [DataRow("", "")]
    [DataRow("b.rs", "b.rs")]
    [DataRow(".env", ".env")]
    [DataRow("./sub\\b.rs", ".+sub+b.rs")]
    [DataRow("sub/./deep//..\\b.rs", "sub+deep+..+b.rs")]
    [DataRow("..\\fix\\.\\sub", "..+fix+sub")]
    [DataRow("sub\\", "sub")]
    [DataRow("/Repos", "+Repos")]
    [DataRow("Z:\\", "Z:+")]
    [DataRow("Z:/Repos\\b", "Z:+Repos+b")]
    [DataRow("Z:.\\sub\\b.rs", "Z:sub+b.rs")]
    [DataRow("1:\\x", "1:+x")]
    [DataRow("\\\\localhost\\z$\\Repos", "++localhost+z$+Repos")]
    [DataRow("//localhost/z$/Repos", "++localhost+z$+Repos")]
    [DataRow("\\\\localhost\\z$", "++localhost+z$+")]
    [DataRow("\\\\?\\Z:\\Repos\\b", "\\\\?\\Z:+Repos+b")]
    [DataRow("\\\\?\\Z:", "\\\\?\\Z:")]
    [DataRow("\\\\.\\Z:\\Repos\\b", "\\\\.\\Z:+Repos+b")]
    [DataRow("\\\\?\\UNC\\localhost\\z$\\Repos", "\\\\?\\UNC\\localhost\\z$+Repos")]
    public void JoinWith_WindowsPath_JoinsItsComponentsAndKeepsItsPrefix(string path, string expected) =>
        Assert.AreEqual(expected, FdPathComponents.JoinWith(path, '\\', "+"));

    [TestMethod]
    [DataRow("//localhost", "+localhost")]
    [DataRow("///share", "+share")]
    public void JoinWith_TwoSeparatorsWithoutAServerAndAShare_IsAPlainRoot(string path, string expected) =>
        Assert.AreEqual(expected, FdPathComponents.JoinWith(path, '\\', "+"));

    [TestMethod]
    [DataRow("./a\\b//c", ".::a\\b::c")]
    [DataRow("//a/b", "::a::b")]
    [DataRow("C:/x", "C:::x")]
    [DataRow("a/../b/", "a::..::b")]
    public void JoinWith_UnixPath_SplitsAtSlashesOnlyAndTakesALongSeparator(string path, string expected) =>
        Assert.AreEqual(expected, FdPathComponents.JoinWith(path, '/', "::"));

    [TestMethod]
    public void JoinWith_NoSeparator_ReturnsThePathAsItIs() =>
        Assert.AreEqual("sub//./b\\", FdPathComponents.JoinWith("sub//./b\\", '\\', null));

    [TestMethod]
    public void JoinWith_EmptySeparator_RunsTheComponentsTogether() =>
        Assert.AreEqual("Z:ReposSnip", FdPathComponents.JoinWith("Z:\\Repos\\Snip", '\\', string.Empty));

    [TestMethod]
    public void JoinWith_NullPath_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => FdPathComponents.JoinWith(null!, '/', null));
}
