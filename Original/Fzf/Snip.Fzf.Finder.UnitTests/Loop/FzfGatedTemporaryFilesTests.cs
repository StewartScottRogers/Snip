using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The gate is open here; Snip.Mcp.UnitTests, whose process closes it, shows the refusals.</summary>
[TestClass]
public sealed class FzfGatedTemporaryFilesTests
{
    [TestMethod]
    public void CreateAndDelete_OpenGate_UseTheStore()
    {
        RecordingFiles files = new();
        FzfGatedTemporaryFiles gated = new(files);

        string path = gated.Create("text");
        gated.Delete(path);

        Assert.AreEqual("created text", path);
        Assert.AreEqual(path, files.Deleted);
    }

    private sealed class RecordingFiles : IFzfTemporaryFileStore
    {
        public string? Deleted { get; private set; }

        public string Create(string content) => "created " + content;

        public void Delete(string path) => Deleted = path;
    }
}