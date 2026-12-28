using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Trash;

[TestClass]
public sealed class FreeDesktopTrashTests
{
    private const string Item = "/work/t/big.bin";
    private const string Trash = "/home/u/.local/share/Trash";

    private readonly FakeTrashFiles files = new();
    private readonly Dictionary<string, string> variables = new() { ["HOME"] = "/home/u" };
    private readonly ManualClock clock = new();

    [TestMethod]
    public void Move_File_PutsItInFilesAndWritesWhereItWas()
    {
        files.Entries["/work/t/a b%é"] = new(TrashEntryType.File, 420);

        TrashResult result = Move("/work/t/a b%é", "a b%é");

        Assert.AreEqual(new TrashResult(true, null), result);
        Assert.IsTrue(files.Entries.ContainsKey($"{Trash}/files/a b%é"));
        Assert.IsFalse(files.Entries.ContainsKey("/work/t/a b%é"));
        string info = files.Contents[$"{Trash}/info/a b%é.trashinfo"];
        StringAssert.StartsWith(info, "[Trash Info]\nPath=/work/t/a%20b%25%C3%A9\nDeletionDate=");
        Assert.MatchesRegex(@"DeletionDate=\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\n$", info);
        Assert.AreEqual(448, files.Entries[$"{Trash}/files"].Permissions);
        Assert.AreEqual(448, files.Entries["/home/u/.local"].Permissions);
    }

    [TestMethod]
    public void Move_XdgDataHome_IsUsedInPlaceOfTheHomeDirectory()
    {
        variables["XDG_DATA_HOME"] = "data/";

        Assert.IsTrue(Move().Moved);

        Assert.IsTrue(files.Entries.ContainsKey("data/Trash/files/big.bin"));
    }

    [TestMethod]
    public void Move_WithoutHome_Fails()
    {
        variables.Clear();

        Assert.AreEqual(TrashResult.Failed("$HOME is not defined"), Move());
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Move_DataHomeIsAFile_SaysItIsNoDirectory()
    {
        variables["XDG_DATA_HOME"] = "/work/t/big.bin";

        Assert.AreEqual("mkdir /work/t/big.bin: not a directory", Move().Failure);
    }

    [TestMethod]
    public void Move_TrashThatCannotBeMade_SaysWhy()
    {
        files.Failures[$"mkdir {Trash}"] = FakeTrashFiles.Denied;

        Assert.AreEqual($"mkdir {Trash}: permission denied", Move().Failure);
    }

    [TestMethod]
    public void Move_DirectoryMadeMeanwhile_IsUsed()
    {
        files.BeforeChange = call =>
        {
            if (call == $"mkdir {Trash}")
            {
                files.Entries[Trash] = new(TrashEntryType.Directory, 448);
            }
        };

        Assert.IsTrue(Move().Moved);
    }

    [TestMethod]
    public void Move_NameAlreadyInTheTrash_TakesTheNextFreeName()
    {
        files.Entries[$"{Trash}/files/big.bin"] = new(TrashEntryType.File, 420);
        files.Entries[$"{Trash}/info/big.bin.2.trashinfo"] = new(TrashEntryType.File, 384);

        Assert.IsTrue(Move().Moved);

        Assert.IsTrue(files.Entries.ContainsKey($"{Trash}/files/big.bin.3"));
        Assert.IsTrue(files.Entries.ContainsKey($"{Trash}/info/big.bin.3.trashinfo"));
    }

    [TestMethod]
    public void Move_FileWithoutInfoAppearsMeanwhile_IsNotOverwritten()
    {
        files.BeforeChange = call =>
        {
            if (call == $"create {Trash}/info/big.bin.trashinfo")
            {
                files.Entries[$"{Trash}/files/big.bin"] = new(TrashEntryType.File, 1);
            }
        };

        Assert.IsTrue(Move().Moved);

        Assert.AreEqual(1, files.Entries[$"{Trash}/files/big.bin"].Permissions);
        Assert.IsFalse(files.Entries.ContainsKey($"{Trash}/info/big.bin.trashinfo"));
        Assert.IsTrue(files.Entries.ContainsKey($"{Trash}/files/big.bin.2"));
    }

    [TestMethod]
    public void Move_NameTakenAtTheRename_TakesAnother()
    {
        int renames = 0;
        files.BeforeChange = call =>
        {
            if (call == $"rename {Item}")
            {
                files.Failures.Remove(call);
                if (renames++ == 0)
                {
                    files.Failures[call] = FakeTrashFiles.Exists;
                    files.Entries[$"{Trash}/files/big.bin"] = new(TrashEntryType.File, 1);
                }
            }
        };

        Assert.IsTrue(Move().Moved);

        Assert.IsFalse(files.Entries.ContainsKey($"{Trash}/info/big.bin.trashinfo"));
        Assert.IsTrue(files.Entries.ContainsKey($"{Trash}/files/big.bin.2"));
    }

    [TestMethod]
    [DataRow($"lstat {Trash}/files/big.bin", $"lstat {Trash}/files/big.bin: permission denied")]
    [DataRow($"create {Trash}/info/big.bin.trashinfo", $"open {Trash}/info/big.bin.trashinfo: permission denied")]
    [DataRow($"rename {Item}", $"rename {Item} {Trash}/files/big.bin: permission denied")]
    public void Move_Refused_SaysWhyAndLeavesTheItemAndNoInfo(string call, string failure)
    {
        files.Failures[call] = FakeTrashFiles.Denied;

        Assert.AreEqual(TrashResult.Failed(failure), Move());

        Assert.IsTrue(files.Entries.ContainsKey(Item));
        Assert.IsFalse(files.Entries.ContainsKey($"{Trash}/info/big.bin.trashinfo"));
    }

    [TestMethod]
    public void Move_SecondLookAtTheDestinationFails_RemovesTheInfo()
    {
        files.BeforeChange = call =>
        {
            if (call.StartsWith("create ", StringComparison.Ordinal))
            {
                files.Failures[$"lstat {Trash}/files/big.bin"] = FakeTrashFiles.Denied;
            }
        };

        Assert.AreEqual($"lstat {Trash}/files/big.bin: permission denied", Move().Failure);
        Assert.IsFalse(files.Entries.ContainsKey($"{Trash}/info/big.bin.trashinfo"));
    }

    [TestMethod]
    public void Move_EveryNameTaken_GivesUp()
    {
        for (int number = 1; number <= 10_001; number++)
        {
            files.Entries[$"{Trash}/files/big.bin{(number == 1 ? string.Empty : $".{number}")}"] = new(TrashEntryType.File, 420);
        }

        Assert.AreEqual("could not find unique trash name for big.bin", Move().Failure);
    }

    [TestMethod]
    public void Move_EveryRenameFindsTheNameTaken_GivesUp()
    {
        files.Failures[$"rename {Item}"] = FakeTrashFiles.Exists;

        Assert.AreEqual("could not find unique trash name for big.bin", Move().Failure);
        Assert.IsTrue(files.Entries.ContainsKey(Item));
    }

    [TestMethod]
    public void Move_ToAnotherDevice_CopiesAllOfItInTheNamesOrderThenRemovesIt()
    {
        MakeTree();

        Assert.IsTrue(Move("/work/t/dir", "dir").Moved);

        Assert.AreSequenceEqual(
            [
                "copy /work/t/dir/a",
                "symlink /work/t/dir/link",
                "copy /work/t/dir/sub/deep",
            ],
            files.Changes.Where(change => change.StartsWith("copy ", StringComparison.Ordinal) || change.StartsWith("symlink ", StringComparison.Ordinal)));
        Assert.AreEqual(416, files.Entries[$"{Trash}/files/dir/sub/deep"].Permissions);
        Assert.AreEqual(TrashEntryType.Link, files.Entries[$"{Trash}/files/dir/link"].Type);
        Assert.IsFalse(files.Entries.Keys.Any(path => path.StartsWith("/work/t/dir", StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("copy /work/t/dir/sub/deep", "copy /work/t/dir/sub/deep: permission denied")]
    [DataRow("list /work/t/dir/sub", "open /work/t/dir/sub: permission denied")]
    [DataRow("lstat /work/t/dir/a", "lstat /work/t/dir/a: permission denied")]
    [DataRow("symlink /work/t/dir/link", $"symlink {Trash}/files/dir/link: permission denied")]
    [DataRow($"mkdir {Trash}/files/dir/sub", $"mkdir {Trash}/files/dir/sub: permission denied")]
    public void Move_CopyThatFails_RemovesTheCopyAndKeepsTheOriginal(string call, string failure)
    {
        MakeTree();
        files.Failures[call] = FakeTrashFiles.Denied;

        Assert.AreEqual(failure, Move("/work/t/dir", "dir").Failure);

        Assert.IsTrue(files.Entries.ContainsKey("/work/t/dir/sub/deep"));
        Assert.IsFalse(files.Entries.Keys.Any(path => path.StartsWith($"{Trash}/files/dir", StringComparison.Ordinal)));
        Assert.IsFalse(files.Entries.ContainsKey($"{Trash}/info/dir.trashinfo"));
    }

    [TestMethod]
    public void Move_NamedPipeToAnotherDevice_IsNotCopied()
    {
        MakeTree();
        files.Entries["/work/t/dir/sub/pipe"] = new(TrashEntryType.Special, 420, "p---------");

        Assert.AreEqual("unsupported file type p---------: /work/t/dir/sub/pipe", Move("/work/t/dir", "dir").Failure);

        Assert.IsTrue(files.Entries.ContainsKey("/work/t/dir/a"));
        Assert.IsFalse(files.Entries.ContainsKey($"{Trash}/files/dir"));
    }

    [TestMethod]
    public void Move_OriginalThatCannotBeRemoved_KeepsTheWholeCopy()
    {
        MakeTree();
        files.Failures["remove /work/t/dir/sub/deep"] = FakeTrashFiles.Denied;

        Assert.AreEqual("unlinkat /work/t/dir/sub/deep: permission denied", Move("/work/t/dir", "dir").Failure);

        Assert.IsTrue(files.Entries.ContainsKey($"{Trash}/files/dir/sub/deep"));
        Assert.IsTrue(files.Entries.ContainsKey("/work/t/dir/sub/deep"));
    }

    [TestMethod]
    public void Move_OriginalThatCannotBeLookedAtOnceCopied_IsKept()
    {
        MakeTree();
        files.BeforeChange = call =>
        {
            if (call == "copy /work/t/dir/sub/deep")
            {
                files.Failures["lstat /work/t/dir"] = FakeTrashFiles.Denied;
            }
        };

        Assert.AreEqual("unlinkat /work/t/dir: permission denied", Move("/work/t/dir", "dir").Failure);

        Assert.IsTrue(files.Entries.ContainsKey("/work/t/dir/sub/deep"));
    }

    [TestMethod]
    public void Move_DirectoryThatHoldsTheTrash_IsNotCopiedIntoItself()
    {
        files.Failures["rename /home/u"] = FakeTrashFiles.OtherDevice;

        Assert.AreEqual($"rename /home/u {Trash}/files/u: invalid argument", Move("/home/u", "u").Failure);

        Assert.IsFalse(files.Changes.Any(change => change.StartsWith("copy ", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Move_ToAnotherDevice_NeverRemovesWhatTookTheName()
    {
        MakeTree();
        files.BeforeChange = call =>
        {
            if (call == "rename /work/t/dir" && !files.Entries.ContainsKey($"{Trash}/files/dir"))
            {
                files.Entries[$"{Trash}/files/dir"] = new(TrashEntryType.File, 1);
            }
        };

        Assert.IsTrue(Move("/work/t/dir", "dir").Failure is null);

        Assert.AreEqual(1, files.Entries[$"{Trash}/files/dir"].Permissions);
    }

    [TestMethod]
    public void Move_WhereSideEffectsAreRefused_LeavesTheItem()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        TrashResult result = new FreeDesktopTrash(files, variables.GetValueOrDefault, clock).Move(Item, "big.bin");

        Assert.IsFalse(result.Moved);
        StringAssert.Contains(result.Failure, "writing the file '/work/t/big.bin'");
        Assert.IsEmpty(files.Changes);
    }

    private void MakeTree()
    {
        files.Entries["/work/t/dir"] = new(TrashEntryType.Directory, 493);
        files.Entries["/work/t/dir/sub"] = new(TrashEntryType.Directory, 488);
        files.Entries["/work/t/dir/sub/deep"] = new(TrashEntryType.File, 416);
        files.Entries["/work/t/dir/link"] = new(TrashEntryType.Link, 511);
        files.Entries["/work/t/dir/a"] = new(TrashEntryType.File, 420);
        files.Failures["rename /work/t/dir"] = FakeTrashFiles.OtherDevice;
    }

    private TrashResult Move(string path = Item, string name = "big.bin") => new FreeDesktopTrash(files, variables.GetValueOrDefault, clock).Move(path, name);
}
