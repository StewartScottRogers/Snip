using System.Collections.Concurrent;

using Snip.Ignore;

namespace Snip.Walk;

[TestClass]
public sealed class DirectoryWalkerOnDiskTests
{
    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task WalkAsync_OverARealTree_HonoursIgnoreRulesLinksAndTheFileSystemBoundary(bool isOrdered)
    {
        string directory = Directory.CreateTempSubdirectory("snip-walk-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Join(directory, "s", "a", "b"));
            File.WriteAllText(Path.Join(directory, "s", "a", "b", "h"), "");
            File.WriteAllText(Path.Join(directory, "s", "a", "skipped"), "");
            File.WriteAllText(Path.Join(directory, "s", ".ignore"), "skipped\n");
            Directory.CreateSymbolicLink(Path.Join(directory, "s", "a", "up"), Path.Join(directory, "s"));
            WalkOptions options = new() { FollowLinks = true, StayOnFileSystem = true, NameOrder = isOrdered ? StringComparer.Ordinal : null };
            CollectingVisitor visitor = new();

            await new DirectoryWalker(options, new DiskWalkFileSystem(), new DiskIgnoreFileSystem()).WalkAsync(["s"], directory, visitor);

            string[] expected = ["s", Path.Join("s", "a"), Path.Join("s", "a", "b"), Path.Join("s", "a", "b", "h")];
            CollectionAssert.AreEqual(expected, visitor.Paths.Order(StringComparer.Ordinal).ToArray());
            WalkProblem loop = visitor.Problems.Single();
            Assert.AreEqual(WalkProblemKind.LinkLoop, loop.Kind);
            Assert.AreEqual("s", loop.LoopAncestorPath);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class CollectingVisitor : IWalkVisitor
    {
        public ConcurrentQueue<string> Paths { get; } = [];

        public ConcurrentQueue<WalkProblem> Problems { get; } = [];

        public WalkAction VisitEntry(WalkEntry entry)
        {
            Paths.Enqueue(entry.Path);
            return WalkAction.Continue;
        }

        public void VisitProblem(WalkProblem problem) => Problems.Enqueue(problem);

        public void VisitIgnoreFileError(IgnoreFileError error) => Assert.Fail(error.Path);
    }
}
