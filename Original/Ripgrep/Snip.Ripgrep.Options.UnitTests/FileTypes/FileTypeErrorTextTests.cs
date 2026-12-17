using Snip.Globset;

namespace Snip.Ripgrep.Options.FileTypes;

[TestClass]
public sealed class FileTypeErrorTextTests
{
    [TestMethod]
    public void Format_DanglingEscape_GivesGlobsetsText()
    {
        GlobSyntaxException error = Assert.ThrowsExactly<GlobSyntaxException>(() => Glob.Parse("a\\", new GlobOptions { BackslashEscapes = true }));

        Assert.AreEqual("error parsing glob 'a\\': dangling '\\'", FileTypeGlobErrorText.Format(error));
    }

    [TestMethod]
    public void Constructors_CarryRgsMessages()
    {
        InvalidOperationException cause = new();

        Assert.AreEqual(FileTypeException.InvalidDefinitionMessage, new FileTypeException().Message);
        Assert.AreEqual("unrecognized file type: x", new FileTypeException(FileTypeException.UnrecognizedFileTypeMessage("x")).Message);
        Assert.AreSame(cause, new FileTypeException("m", cause).InnerException);
    }
}
