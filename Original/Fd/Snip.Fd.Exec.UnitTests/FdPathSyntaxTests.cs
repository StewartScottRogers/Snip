namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdPathSyntaxTests
{
    [TestMethod]
    public void IsSeparator_WindowsSyntax_AcceptsBothSlashes()
    {
        FdPathSyntax syntax = FdPathSyntax.Windows;

        bool[] answers = [syntax.IsSeparator('\\'), syntax.IsSeparator('/'), syntax.IsSeparator('a')];

        CollectionAssert.AreEqual(new[] { true, true, false }, answers);
    }

    [TestMethod]
    public void IsSeparator_UnixSyntax_AcceptsForwardSlashOnly()
    {
        FdPathSyntax syntax = FdPathSyntax.Unix;

        bool[] answers = [syntax.IsSeparator('/'), syntax.IsSeparator('\\')];

        CollectionAssert.AreEqual(new[] { true, false }, answers);
    }

    [TestMethod]
    public void Current_ThisPlatform_JoinsWithTheNativeSeparator()
    {
        FdPathSyntax syntax = FdPathSyntax.Current;

        Assert.AreEqual(Path.DirectorySeparatorChar, syntax.JoinSeparator);
        Assert.AreEqual(OperatingSystem.IsWindows(), syntax.HasDriveLetters);
        Assert.IsTrue(syntax.IsSeparator(Path.AltDirectorySeparatorChar));
    }
}
