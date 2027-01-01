using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Trash;

namespace Snip.Gdu.Tui.Actions.Deletion;

[TestClass]
public sealed class ItemDeleterTests
{
    private readonly FakeDeletionFiles files = new();

    [TestMethod]
    public void Delete_Directory_DeletesWhatIsInItFirstAndNothingElse()
    {
        DeletionOutcome outcome = Do(files, "a", DeletionMode.Delete);

        Assert.IsNull(outcome.Failure);
        Assert.HasCount(1, outcome.Changed);
        Assert.AreSequenceEqual(
            ["delete /work/t/a/one.txt", "delete /work/t/a/b/two.json", "delete /work/t/a/b", "delete /work/t/a"],
            files.Changes);
    }

    [TestMethod]
    public void Delete_SymbolicLink_DeletesTheLinkAndNotWhatItPointsAt()
    {
        DeletionOutcome outcome = Do(files, "link", DeletionMode.Delete);

        Assert.IsNull(outcome.Failure);
        Assert.AreSequenceEqual(["delete /work/t/link"], files.Changes);
        Assert.AreEqual(DiskEntryKind.File, files.KindOf("/outside/precious"));
    }

    [TestMethod]
    public void Delete_DirectoryWithALinkSinceTheScan_DeletesTheLinkItself()
    {
        files.Entries["/work/t/empty/new"] = DiskEntryKind.Link;

        Do(files, "empty", DeletionMode.Delete);

        Assert.AreSequenceEqual(["delete /work/t/empty/new", "delete /work/t/empty"], files.Changes);
    }

    [TestMethod]
    public void Delete_FileInUse_DeletesTheRestAndGivesTheFirstReason()
    {
        files.Failures["/work/t/a/b/two.json"] = "in use";

        DeletionOutcome outcome = Do(files, "a", DeletionMode.Delete);

        Assert.AreEqual("RemoveAll a: in use", outcome.Failure);
        Assert.IsEmpty(outcome.Changed);
        Assert.AreSequenceEqual(["delete /work/t/a/one.txt"], files.Changes);
    }

    [TestMethod]
    public void Delete_DirectoryThatCannotBeListed_GivesThatReason()
    {
        files.Failures["list /work/t/a/b"] = "permission denied";

        Assert.AreEqual("RemoveAll a: permission denied", Do(files, "a", DeletionMode.Delete).Failure);
    }

    [TestMethod]
    public void Delete_ItemGoneAlready_Succeeds()
    {
        files.Entries.Remove("/work/t/big.bin");

        DeletionOutcome outcome = Do(files, "big.bin", DeletionMode.Delete);

        Assert.IsNull(outcome.Failure);
        Assert.HasCount(1, outcome.Changed);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    [DataRow("Delete", true, "The system cannot find the file specified.")]
    [DataRow("Empty", false, "no such file or directory")]
    public void Prepare_RootGone_SaysSo(string mode, bool isWindows, string reason)
    {
        FakeDeletionFiles gone = new() { IsWindows = isWindows };
        gone.Entries.Remove("/work/t");

        Assert.AreEqual("open /work/t: " + reason, Do(gone, "big.bin", Enum.Parse<DeletionMode>(mode)).Failure);
        Assert.IsEmpty(gone.Changes);
    }

    [TestMethod]
    [DataRow("Delete", "RemoveAll a/one.txt: path escapes from parent")]
    [DataRow("Empty", "statat a/one.txt: path escapes from parent")]
    public void Prepare_DirectoryAboveIsALinkNowOnWindows_TouchesNothing(string modeName, string expected)
    {
        DeletionMode mode = Enum.Parse<DeletionMode>(modeName);
        FakeDeletionFiles swapped = new() { IsWindows = true };
        swapped.Entries["/work/t/a"] = DiskEntryKind.Link;
        DiskItem item = Find("a/one.txt");
        ItemDeleter deleter = new(swapped, inParallel: false);

        Assert.IsNull(deleter.RefusalOf(item, mode));
        Assert.AreEqual(expected, deleter.Prepare(item, mode)().Failure);
        Assert.IsEmpty(swapped.Changes);
    }

    [TestMethod]
    public void RefusalOf_DirectoryAboveIsALinkNowOffWindows_IsGivenBeforeAndAfterAsking()
    {
        const string Expected = "path changed on disk since the scan and now resolves outside the scanned root";
        files.Entries["/work/t/a"] = DiskEntryKind.Link;
        DiskItem item = Find("a/one.txt");
        ItemDeleter deleter = new(files, inParallel: false);

        Assert.AreEqual(Expected, deleter.RefusalOf(item, DeletionMode.Delete));
        Assert.AreEqual(Expected, deleter.Prepare(item, DeletionMode.Delete)().Failure);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void RefusalOf_ScannedRoot_MayOnlyBeEmptied()
    {
        DiskItem root = ((DiskDirectory)FixtureTree.Scan("/work/t", "/work/u")).Children[0];
        ItemDeleter deleter = new(files, inParallel: false);

        Assert.AreEqual("a scanned root cannot be removed", deleter.RefusalOf(root, DeletionMode.Delete));
        Assert.IsNull(deleter.RefusalOf(root, DeletionMode.Empty));
        Assert.IsNull(deleter.RefusalOf(((DiskDirectory)root).Children[0], DeletionMode.Empty));
        Assert.AreEqual("a scanned root cannot be removed", deleter.Prepare(root, DeletionMode.Delete)().Failure);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Empty_Directory_DeletesItsEntriesLargestFirstAndKeepsIt()
    {
        DeletionOutcome outcome = Do(files, "a", DeletionMode.Empty);

        Assert.IsNull(outcome.Failure);
        Assert.AreSequenceEqual(["b", "one.txt"], outcome.Changed.Select(item => item.Name));
        Assert.AreSequenceEqual(["delete /work/t/a/b/two.json", "delete /work/t/a/b", "delete /work/t/a/one.txt"], files.Changes);
    }

    [TestMethod]
    public void Empty_DirectoryWithAnEntryInUse_StopsThereAndNamesIt()
    {
        files.Failures["/work/t/a/one.txt"] = "in use";

        DeletionOutcome outcome = Do(files, "a", DeletionMode.Empty);

        Assert.AreEqual("RemoveAll a/one.txt: in use", outcome.Failure);
        Assert.AreSequenceEqual(["b"], outcome.Changed.Select(item => item.Name));
    }

    [TestMethod]
    public void Empty_File_TruncatesIt()
    {
        DeletionOutcome outcome = Do(files, "a/one.txt", DeletionMode.Empty);

        Assert.IsNull(outcome.Failure);
        Assert.HasCount(1, outcome.Changed);
        Assert.AreSequenceEqual(["truncate /work/t/a/one.txt"], files.Changes);
    }

    [TestMethod]
    public void Empty_SymbolicLink_IsRefused()
    {
        DeletionOutcome outcome = Do(files, "link", DeletionMode.Empty);

        Assert.AreEqual("only regular files can be emptied", outcome.Failure);
        Assert.IsEmpty(outcome.Changed);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Empty_FileThatCannotBeOpened_SaysWhetherLookingOrOpeningFailed()
    {
        files.LookFailures["/work/t/big.bin"] = "in use";
        files.Failures["/work/t/a/one.txt"] = "Access is denied.";

        Assert.AreEqual("statat big.bin: in use", Do(files, "big.bin", DeletionMode.Empty).Failure);
        Assert.AreEqual("openat a/one.txt: Access is denied.", Do(files, "a/one.txt", DeletionMode.Empty).Failure);
    }

    [TestMethod]
    public void Empty_FileGone_SaysWhetherItsDirectoryIsThere()
    {
        FakeDeletionFiles windows = new() { IsWindows = true };
        windows.Entries.Remove("/work/t/a/one.txt");
        string? fileGone = Do(windows, "a/one.txt", DeletionMode.Empty).Failure;
        windows.Entries.Remove("/work/t/a");

        Assert.AreEqual("statat a/one.txt: The system cannot find the file specified.", fileGone);
        Assert.AreEqual("statat a/one.txt: The system cannot find the path specified.", Do(windows, "a/one.txt", DeletionMode.Empty).Failure);
    }

    [TestMethod]
    public void Empty_ImportedFileWithABadName_IsRefused()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/work/t"},{"name":"..\\x","asize":1,"dsize":1}]]""";
        DiskItem file = ((DiskDirectory)JsonAnalysisReader.Read(Export, windows: false).Root!).Children[0];
        FakeDeletionFiles windows = new() { IsWindows = true };

        Assert.AreEqual("the item name is not a single path element", new ItemDeleter(windows, inParallel: false).Prepare(file, DeletionMode.Empty)().Failure);
    }

    [TestMethod]
    public void Delete_InParallel_DeletesTheSubdirectoriesAndThenTheRest()
    {
        DeletionOutcome outcome = Do(files, "a", DeletionMode.Delete, inParallel: true);

        Assert.IsNull(outcome.Failure);
        Assert.AreSequenceEqual(
            ["delete /work/t/a/b/two.json", "delete /work/t/a/b", "delete /work/t/a/one.txt", "delete /work/t/a"],
            files.Changes);
    }

    [TestMethod]
    public void Delete_InParallelWithASubdirectoryThatStays_LeavesTheRest()
    {
        files.Failures["/work/t/a/b/two.json"] = "in use";

        Assert.AreEqual("RemoveAll a/b: in use", Do(files, "a", DeletionMode.Delete, inParallel: true).Failure);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Delete_InParallelADirectoryThatIsALinkNow_DeletesOnlyTheLink()
    {
        files.Entries["/work/t/a"] = DiskEntryKind.Link;

        Assert.IsNull(Do(files, "a", DeletionMode.Delete, inParallel: true).Failure);
        Assert.AreSequenceEqual(["delete /work/t/a"], files.Changes);
    }

    [TestMethod]
    public void Delete_InParallelASubdirectoryWithABadName_IsRefused()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/work/t"},[{"name":"a"},[{"name":"..\\x"}]]]]""";
        DiskItem directory = ((DiskDirectory)JsonAnalysisReader.Read(Export, windows: false).Root!).Children[0];
        FakeDeletionFiles windows = new() { IsWindows = true };

        DeletionOutcome outcome = new ItemDeleter(windows, inParallel: true).Prepare(directory, DeletionMode.Delete)();

        Assert.AreEqual("the item name is not a single path element", outcome.Failure);
        Assert.IsEmpty(windows.Changes);
    }

    [TestMethod]
    public void Delete_RootThatEndsWithTheSeparator_JoinsNamesOnce()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/"},{"name":"f","asize":1,"dsize":1}]]""";
        DiskItem file = ((DiskDirectory)JsonAnalysisReader.Read(Export, windows: false).Root!).Children[0];
        files.Entries["/"] = DiskEntryKind.Directory;
        files.Entries["/f"] = DiskEntryKind.File;

        new ItemDeleter(files, inParallel: false).Prepare(file, DeletionMode.Delete)();

        Assert.AreSequenceEqual(["delete /f"], files.Changes);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("changed since the scan")]
    public void Trash_MovesTheItemOnlyWhenNothingIsFoundChanged(string? change)
    {
        RecordingTrash trash = new();
        DiskItem item = Find("a");

        DeletionOutcome outcome = new ItemDeleter(new FakeDeletionFiles(), inParallel: false, _ => change, trash).Prepare(item, DeletionMode.Trash)();

        Assert.AreEqual(change, outcome.Failure);
        Assert.HasCount(change is null ? 1 : 0, trash.Moved);
        Assert.HasCount(change is null ? 1 : 0, outcome.Changed);
    }

    private sealed class RecordingTrash : ITrash
    {
        public List<string> Moved { get; } = [];

        public TrashResult Move(string path, string name)
        {
            Moved.Add(name);
            return new TrashResult(true, null);
        }
    }

    private static DeletionOutcome Do(FakeDeletionFiles files, string path, DeletionMode mode, bool inParallel = false) =>
        new ItemDeleter(files, inParallel).Prepare(Find(path), mode)();

    private static DiskItem Find(string path) =>
        path.Split('/').Aggregate(FixtureTree.Scan("/work/t"), (item, name) => ((DiskDirectory)item).Children.Single(child => child.Name == name));
}
