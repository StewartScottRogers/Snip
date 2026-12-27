using Snip.Ignore;

namespace Snip.Fd;

[TestClass]
public sealed class FdCustomIgnoreErrorTextTests
{
    private const string Start = "[fd error]: Malformed pattern in custom ignore file. ";

    [TestMethod]
    public void Line_DirectoryOffWindows_NamesTheFirstLineAsFdDoes()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-fd-ignore-error-");
        try
        {
            IgnoreFileError unread = new(".", null, null, new UnauthorizedAccessException());

            string? line = FdCustomIgnoreErrorText.Line([unread], windows: false, folder.FullName);

            StringAssert.StartsWith(line, Start + ".: line 1: ");
            StringAssert.EndsWith(line, " (os error 21).\n");
        }
        finally
        {
            folder.Delete();
        }
    }

    [TestMethod]
    public void Line_FileThatIsNoDirectoryOffWindows_GivesTheSystemsReason()
    {
        IgnoreFileError unread = new("no-such-file", null, null, new UnauthorizedAccessException());

        string? line = FdCustomIgnoreErrorText.Line([unread], windows: false, Path.GetTempPath());

        StringAssert.StartsWith(line, Start + "no-such-file: ");
        StringAssert.EndsWith(line, " (os error 13).\n");
    }

    [TestMethod]
    public void Line_BadLineOrNoProblem_SaysNothing()
    {
        Assert.IsNull(FdCustomIgnoreErrorText.Line([new("ig", 1, "a{", new IOException())], windows: false, Path.GetTempPath()));
        Assert.IsNull(FdCustomIgnoreErrorText.Line([], windows: false, Path.GetTempPath()));
    }
}
