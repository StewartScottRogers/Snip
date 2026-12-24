namespace Snip.Bat.UserFiles;

/// <summary>Finding source files below a temporary directory.</summary>
[TestClass]
public sealed class SourceFileSearchTests
{
    private static readonly DiskBatUserFiles Files = new(OperatingSystem.IsWindows());

    [TestMethod]
    public void FindBelow_Tree_GivesTheFilesOfTheExtensionInOrdinalOrder()
    {
        InDirectory(directory =>
        {
            foreach (string name in new[] { "b.x", "C.x", "a.X", "c/z.x", "c/d/y.x", "e.txt", ".x" })
            {
                Write(directory, name);
            }

            Assert.AreEqual("C.x|b.x|c/d/y.x|c/z.x", string.Join('|', Relative(directory, StringComparison.Ordinal)));
            Assert.Contains("a.X", Relative(directory, StringComparison.OrdinalIgnoreCase));
        });
    }

    [TestMethod]
    public void FindBelow_NoDirectoryOrAFile_FindsNothing()
    {
        InDirectory(directory =>
        {
            Write(directory, "file");

            Assert.IsFalse(Files.FindBelow(Path.Combine(directory, "none"), ".x", StringComparison.Ordinal).Exists);
            BatSourceFiles file = Files.FindBelow(Path.Combine(directory, "file"), ".x", StringComparison.Ordinal);
            Assert.IsTrue(file.Exists && file.Paths.Count == 0 && file.Error is null);
        });
    }

    [TestMethod]
    public void FindBelow_TooDeep_IsRefused()
    {
        InDirectory(directory =>
        {
            _ = Directory.CreateDirectory(Path.Combine(directory, string.Join(Path.DirectorySeparatorChar, Enumerable.Repeat("d", 33))));

            BatSourceFiles found = Files.FindBelow(directory, ".x", StringComparison.Ordinal);

            Assert.IsEmpty(found.Paths);
            StringAssert.EndsWith(found.Error, "' is more than 32 directories down, or a link leads back up");
        });
    }

    [TestMethod]
    [DataRow(1001, ".x", "there are more than 1000 '.x' files")]
    [DataRow(10_001, ".y", "there are more than 10000 files and directories")]
    public void FindBelow_TooMany_IsRefused(int count, string extension, string problem)
    {
        InDirectory(directory =>
        {
            for (int number = 0; number < count; number++)
            {
                File.Create(Path.Combine(directory, number + extension)).Dispose();
            }

            Assert.AreEqual($"{directory}: {problem}", Files.FindBelow(directory, ".x", StringComparison.Ordinal).Error);
        });
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)] // Windows lets only an administrator or a developer make links.
    public void FindBelow_Links_AreFollowedAndALoopEnds()
    {
        InDirectory(directory =>
        {
            Write(directory, "outside/a.x");
            string inside = Directory.CreateDirectory(Path.Combine(directory, "inside")).FullName;
            _ = Directory.CreateSymbolicLink(Path.Combine(inside, "link"), Path.Combine(directory, "outside"));

            Assert.HasCount(1, Files.FindBelow(inside, ".x", StringComparison.Ordinal).Paths);

            _ = Directory.CreateSymbolicLink(Path.Combine(inside, "loop"), inside);
            _ = Directory.CreateSymbolicLink(Path.Combine(inside, "loop2"), inside);
            Assert.IsNotNull(Files.FindBelow(inside, ".x", StringComparison.Ordinal).Error);
        });
    }

    [TestMethod]
    public void WriteNew_ExistingFile_FailsAndLeavesIt()
    {
        InDirectory(directory =>
        {
            Write(directory, "a");

            Assert.IsNotNull(Files.WriteNew(Path.Combine(directory, "a"), [1]));
            Assert.AreEqual("x", File.ReadAllText(Path.Combine(directory, "a")));
        });
    }

    [TestMethod]
    public void WriteWhole_DiskThatFills_DeletesTheFileAndFails()
    {
        InDirectory(directory =>
        {
            string path = Path.Combine(directory, "a");
            File.WriteAllText(path, "x");

            Assert.ThrowsExactly<IOException>(() => DiskBatUserFiles.WriteWhole(new FullDisk(), [1], path));

            Assert.IsFalse(File.Exists(path));
        });
    }

    [TestMethod]
    public void ReadStart_File_GivesNoMoreThanAsked()
    {
        InDirectory(directory =>
        {
            File.WriteAllText(Path.Combine(directory, "a"), "12345");

            CollectionAssert.AreEqual("123"u8.ToArray(), Files.ReadStart(Path.Combine(directory, "a"), 3).Bytes);
            CollectionAssert.AreEqual("12345"u8.ToArray(), Files.ReadStart(Path.Combine(directory, "a"), 9).Bytes);
            Assert.IsNotNull(Files.ReadStart(Path.Combine(directory, "none"), 9).Error);
        });
    }

    private static string[] Relative(string directory, StringComparison comparison) =>
        [.. Files.FindBelow(directory, ".x", comparison).Paths.Select(path => Path.GetRelativePath(directory, path).Replace('\\', '/'))];

    private static void Write(string directory, string name)
    {
        string path = Path.Combine(directory, name.Replace('/', Path.DirectorySeparatorChar));
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
    }

    private static void InDirectory(Action<string> test)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-view-");
        try
        {
            test(directory.FullName);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class FullDisk : MemoryStream
    {
        public override void Write(ReadOnlySpan<byte> buffer) => throw new IOException("full");

        public override void Write(byte[] buffer, int offset, int count) => throw new IOException("full");
    }
}
