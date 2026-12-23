using Snip.Ignore;

namespace Snip.Fd;

/// <summary>Every expected line was measured on fd 10.5.2, with a file of <c>a</c> and the bad line below it.</summary>
[TestClass]
public sealed class FdGlobalIgnoreErrorTextTests
{
    private const string Start = "[fd error]: Malformed pattern in global ignore file. /h/fd/ignore: ";

    [TestMethod]
    [DataRow("a{", "error parsing glob 'a{': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    [DataRow("/x{  ", "error parsing glob '/x{': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    [DataRow("!/x{/", "error parsing glob '!/x{/': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    [DataRow("x}", "error parsing glob 'x}': unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)")]
    [DataRow("[z-a]", "error parsing glob '[z-a]': invalid range; 'z' > 'a'")]
    [DataRow("x\\", "error parsing glob 'x\\': dangling '\\'")]
    public void Line_OneLineThatIsNoGlob_NamesTheFileTheLineAndTheFault(string badLine, string expected)
    {
        Assert.AreEqual($"{Start}line 2: {expected}.\n", LineFor($"a\n{badLine}\n"));
    }

    [TestMethod]
    public void Line_ALineThatIsNotUtf8_SaysSo()
    {
        Assert.AreEqual($"{Start}line 2: stream did not contain valid UTF-8.\n", LineFor([(byte)'a', (byte)'\n', 0xFF, (byte)'\n', (byte)'b']));
    }

    [TestMethod]
    [DataRow("a\nb\n", DisplayName = "no bad line")]
    [DataRow("a\nb{\n{c\n", DisplayName = "two bad lines")]
    [DataRow("a\n![\n", DisplayName = "an unclosed class, which is read as itself")]
    public void Line_NoProblemOrSeveral_IsNull(string content)
    {
        Assert.IsNull(LineFor(content));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Line_AFileThatCannotBeReadOnWindows_GivesTheSystemsReason()
    {
        IgnoreFileError error = new("/h/fd/ignore", null, null, new UnauthorizedAccessException());

        Assert.AreEqual($"{Start}Access is denied. (os error 5).\n", FdGlobalIgnoreErrorText.Line([error], windows: true));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Line_AFileThatCannotBeReadOnUnix_GivesTheSystemsReason()
    {
        IgnoreFileError error = new("/h/fd/ignore", null, null, new UnauthorizedAccessException());

        Assert.AreEqual($"{Start}Permission denied (os error 13).\n", FdGlobalIgnoreErrorText.Line([error], windows: false));
    }

    private static string? LineFor(string content) => LineFor(System.Text.Encoding.UTF8.GetBytes(content));

    private static string? LineFor(byte[] content)
    {
        string root = Path.GetTempPath();
        IgnoreOptions options = new() { ExplicitIgnoreFiles = ["/h/fd/ignore"] };
        return FdGlobalIgnoreErrorText.Line(IgnoreDirectory.OpenRoot(options, new OneFile(content), root, root).Errors, OperatingSystem.IsWindows());
    }

    private sealed class OneFile(byte[] content) : IIgnoreFileSystem
    {
        public bool Exists(string path) => false;

        public byte[]? ReadFile(string path) => Path.GetFileName(path) == "ignore" ? content : null;
    }
}
