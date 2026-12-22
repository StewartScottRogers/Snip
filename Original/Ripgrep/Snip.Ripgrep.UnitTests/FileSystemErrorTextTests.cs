namespace Snip.Ripgrep;

[TestClass]
public sealed class FileSystemErrorTextTests
{
    [TestMethod]
    public void Describe_WindowsError_TakesTheNumberFromTheHResult()
    {
        StringAssert.EndsWith(FileSystemErrorText.Describe(new IOException("x", unchecked((int)0x80070020)), isWindows: true), " (os error 32)");
        StringAssert.EndsWith(FileSystemErrorText.Describe(new IOException("x", 5), isWindows: true), " (os error 5)");
    }

    [TestMethod]
    public void Describe_UnixError_TakesTheNumberFromTheKindOrTheHResult()
    {
        StringAssert.EndsWith(FileSystemErrorText.Describe(new FileNotFoundException(), isWindows: false), " (os error 2)");
        StringAssert.EndsWith(FileSystemErrorText.Describe(new DirectoryNotFoundException(), isWindows: false), " (os error 2)");
        StringAssert.EndsWith(FileSystemErrorText.Describe(new UnauthorizedAccessException(), isWindows: false), " (os error 13)");
        StringAssert.EndsWith(FileSystemErrorText.Describe(new IOException("x", 40), isWindows: false), " (os error 40)");
    }
}
