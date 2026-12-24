namespace Snip.Duff;

// Expected output is duff 0.5.2 src/duffdriver.c process_args, report_cluster and process_clusters.
[TestClass]
public sealed class DuffCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream_AndIsPorted()
    {
        DuffCommand command = new();

        Assert.AreEqual("duplicates", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("duff", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/elmindreda/duff"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    [TestMethod]
    public void AiHelp_DocumentsEveryOptionAndExitCode()
    {
        string help = new DuffCommand().AiHelp;

        StringAssert.StartsWith(help, "## snip duplicates (duff 0.5.2)");
        foreach (char letter in "0HLPadefhlpqrtvz")
        {
            StringAssert.Contains(help, $"`-{letter}", $"-{letter}");
        }

        StringAssert.Contains(help, "Exit codes: 0");
        StringAssert.Contains(help, "1 for an unknown option");
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new DuffCommand().Run(null!));
    }

    [TestMethod]
    public void Operands_DuplicatesArePrintedUnderTheDefaultDigestHeader()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "abc").AddFile("b", "abc").AddFile("c", "abd");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "a", "b", "c");

        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual("2 files in cluster 1 (3 bytes, digest a9993e364706816aba3e25717850c26c9cd0d89d)\na\nb\n", run.Output);
        Assert.AreEqual(string.Empty, run.Error);
    }

    [TestMethod]
    public void Thorough_UsesTheHeaderWithoutDigest()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "abc").AddFile("b", "abc");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "-t", "a", "b");

        Assert.AreEqual("2 files in cluster 1 (3 bytes)\na\nb\n", run.Output);
    }

    [TestMethod]
    public void NoOperand_ReadsNamesFromStdin_NullTerminatedWithZero()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a b", "x").AddFile("c", "x");

        DuffRun lines = DuffRun.Of(fileSystem, "a b\nc\n", "-f", "%n");
        DuffRun nulls = DuffRun.Of(fileSystem, "a b\0c", "-0", "-f", "%n");

        Assert.AreEqual("2\na b\nc\n", lines.Output);
        Assert.AreEqual("2\0a b\0c\0", nulls.Output);
    }

    [TestMethod]
    public void Excess_ListsAllButTheFirstFile()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "x").AddFile("b", "x").AddFile("c", "x");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "-e", "a", "b", "c");

        Assert.AreEqual("b\nc\n", run.Output);
    }

    [TestMethod]
    public void PhysicalAndIgnoreEmpty_ReachTheGrouping()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "x").AddHardLink("h", "a").AddFile("e1", string.Empty).AddFile("e2", string.Empty);

        DuffRun all = DuffRun.Of(fileSystem, string.Empty, "-f", "%n", "a", "h", "e1", "e2");
        DuffRun some = DuffRun.Of(fileSystem, string.Empty, "-pz", "-f", "%n", "a", "h", "e1", "e2");

        Assert.AreEqual("2\ne1\ne2\n2\na\nh\n", all.Output);
        Assert.AreEqual(string.Empty, some.Output);
    }

    [TestMethod]
    public void DigestOption_ChangesTheHeaderDigest()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "abc").AddFile("b", "abc");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "-d", "sha256", "-l", "1", "-f", "%d", "a", "b");

        Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad\na\nb\n", run.Output);
    }

    [TestMethod]
    public void UnreadableFile_WarnsUnlessQuiet_AndIsLeftOut()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "x").AddFile("b", "x").AddFile("c", "x")
            .AddFailure("read:c", new UnauthorizedAccessException());

        DuffRun loud = DuffRun.Of(fileSystem, string.Empty, "-f", "", "c", "a", "b");
        DuffRun quiet = DuffRun.Of(fileSystem, string.Empty, "-q", "-f", "", "c", "a", "b");

        Assert.AreEqual("a\nb\n", loud.Output);
        Assert.AreEqual("duff: c: Permission denied\n", loud.Error);
        Assert.AreEqual(string.Empty, quiet.Error);
    }

    [TestMethod]
    public void UnknownFileType_PrintsCannotHappen_ExitsOne()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddSpecial("w", DuffPathKind.Unknown);

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "w");

        Assert.AreEqual(1, run.ExitCode);
        Assert.AreEqual("duff: This cannot happen\n", run.Error);
    }

    [TestMethod]
    public void DefaultConstructor_RunsOnTheRealDisk()
    {
        string directory = Directory.CreateTempSubdirectory("snip-duff-").FullName;
        try
        {
            File.WriteAllText(Path.Join(directory, "a"), "same");
            File.WriteAllText(Path.Join(directory, "b"), "same");
            string root = directory.Replace('\\', '/');

            DuffRun run = DuffRun.Of(new DuffCommand(), string.Empty, "-r", "-f", "%n", root);

            Assert.AreEqual(0, run.ExitCode);
            CollectionAssert.AreEquivalent(new[] { "2", $"{root}/a", $"{root}/b", string.Empty }, run.Output.Split('\n'));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void NamesThatEndInCrLf_OnWindows_AreFound()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a b", "x").AddFile("c", "x");

        DuffRun run = DuffRun.Of(fileSystem, "\uFEFFa b\r\nc\r\n\r\n", "-f", "%n");

        Assert.AreEqual(new DuffRun(0, "2\na b\nc\n", string.Empty), run);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void NamesThatEndInCrLf_OffWindows_KeepTheirCarriageReturn()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a\r", "x").AddFile("c", "x").AddFile("d\r", "x");

        DuffRun run = DuffRun.Of(fileSystem, "a\r\nc\r\nd\r\n", "-f", "%n");

        Assert.AreEqual(new DuffRun(0, "2\na\r\nd\r\n", "duff: c\r: No such file or directory\n"), run);
    }

    [TestMethod]
    public void NamesThatHoldNul_EndThere_OnStandardInputAndAsArguments()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "x").AddFile("b", "x");
        DuffRun cluster = new(0, "2\na\nb\n", string.Empty);

        Assert.AreEqual(cluster, DuffRun.Of(fileSystem, "a\0zzz\n\0c\nb\0\n", "-f", "%n"));
        Assert.AreEqual(cluster, DuffRun.Of(fileSystem, string.Empty, "-f", "%n\0%i", "a\0zzz", "\0c", "b\0"));
        Assert.AreEqual(new DuffRun(0, string.Empty, string.Empty), DuffRun.Of(fileSystem, "a\0b\0", "-f", "%n"));
        Assert.AreEqual(new DuffRun(0, string.Empty, "duff: gone: No such file or directory\n"), DuffRun.Of(fileSystem, "gone\0a\n"));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ANameWindowsCannotHold_IsReportedAsGivenWithTheReasonOnce()
    {
        string reason = new System.ComponentModel.Win32Exception(123).Message;

        DuffRun run = DuffRun.Of(new DuffCommand(), "no|such\r\r\n");

        Assert.AreEqual(new DuffRun(0, string.Empty, $"duff: no|such\r: {reason}\n"), run);
    }
}
