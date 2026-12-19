namespace Snip.Fzf.Process.Templates;

[TestClass]
public sealed class FzfExpandedCommandTests
{
    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        RecordingTemporaryFileStore store = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfExpandedCommand(null!, true, [], store));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfExpandedCommand("c", true, null!, store));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfExpandedCommand("c", true, [], null!));
    }

    [TestMethod]
    public void Dispose_EmptyPath_IsSkipped()
    {
        RecordingTemporaryFileStore store = new();
        FzfExpandedCommand command = new("c", true, [string.Empty, "/tmp/a"], store);

        command.Dispose();

        CollectionAssert.AreEqual(new[] { "/tmp/a" }, store.Deleted);
    }
}
