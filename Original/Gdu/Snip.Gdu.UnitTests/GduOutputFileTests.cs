using System.Runtime.Versioning;
using Snip.Gdu.Scanner;
using Snip.SideEffects;

namespace Snip.Gdu;

/// <summary>gdu's <c>--output-file</c> in a temporary directory; the texts are measured with gdu 6.0.0.</summary>
[TestClass]
public sealed class GduOutputFileTests : IDisposable
{
    private const string Export = "[1,2,3]\n";
    private const int NoSpaceLeft = 28;

    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-output-").FullName;

    // Windows may give the temporary directory by a short name, and gdu's messages hold the long one.
    private string Target => Path.Join(EvaluatedLinkPath.Evaluate(_directory, new SystemScanFileSystem()), "out.json");

    private string Beside => Path.Join(Path.GetDirectoryName(Target), ".out.json.5.tmp");

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void CheckWritable_ExistingOrNewFile_IsNullAndChangesNothing()
    {
        Assert.IsNull(NewFile().CheckWritable());
        Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));

        File.WriteAllText(Target, "kept");
        Assert.IsNull(NewFile().CheckWritable());
        AssertOnlyFileHolds("kept");
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the path specified.")]
    [DataRow(false, "no such file or directory")]
    public void CheckWritable_MissingDirectory_IsGdusError(bool windows, string reason)
    {
        string path = Path.Join(_directory, "no", "out.json");

        string? error = new GduOutputFile(path, windows, new SystemScanFileSystem()) { NextNumber = () => 5 }.CheckWritable();

        Assert.AreEqual($"opening output file: open {Path.Join(_directory, "no", ".out.json.5.tmp")}: {reason}", error);
    }

    [TestMethod]
    [DataRow("out.json/x", "x")]
    [DataRow("out.json/a/b/x", "x")]
    [DataRow("out.json/", "out.json")]
    public void CheckWritable_FileGivenAsDirectory_IsGdusError(string path, string name)
    {
        File.WriteAllText(Target, "kept");
        string given = Path.Join(Path.GetDirectoryName(Target), path.Replace('/', Path.DirectorySeparatorChar));

        string? error = new GduOutputFile(given, windows: false, new SystemScanFileSystem()) { NextNumber = () => 5 }.CheckWritable();

        Assert.AreEqual($"opening output file: open {Path.Join(GoFilePath.DirectoryOf(given), $".{name}.5.tmp")}: not a directory", error);
        AssertOnlyFileHolds("kept");
    }

    [TestMethod]
    [DataRow(ScanEntryKind.RegularFile, "not a directory")]
    [DataRow(ScanEntryKind.Directory, "no such file or directory")]
    [DataRow(null, "no such file or directory")]
    public void CheckWritable_BelowALink_NamesWhatTheLinkLeadsTo(ScanEntryKind? leadsTo, string reason)
    {
        string link = Path.Join(_directory, "link");
        OutputFileDisk disk = new(link) { See = _ => OutputFileDisk.Entry(ScanEntryKind.SymbolicLink), LinkTarget = leadsTo is { } kind ? OutputFileDisk.Entry(kind) : null };

        StringAssert.EndsWith(new GduOutputFile(Path.Join(link, "x"), windows: false, disk).CheckWritable(), ": " + reason);
    }

    [TestMethod]
    public void Write_ExistingFile_IsReplacedWhole()
    {
        File.WriteAllText(Target, new string('x', 100));

        Assert.IsNull(NewFile().Write(Export));

        AssertOnlyFileHolds(Export);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void Write_FileOnUnix_KeepsItsPermissionsAndANewOneIsItsOwnersAlone()
    {
        const UnixFileMode OwnersAlone = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        Assert.IsNull(NewFile().Write(Export));
        Assert.AreEqual(OwnersAlone, File.GetUnixFileMode(Target));

        File.SetUnixFileMode(Target, OwnersAlone | UnixFileMode.GroupRead);
        Assert.IsNull(NewFile().Write(Export));
        Assert.AreEqual(OwnersAlone | UnixFileMode.GroupRead, File.GetUnixFileMode(Target));
    }

    [TestMethod]
    [DataRow("kept")]
    [DataRow(null)]
    public void Write_DiskFullHalfWay_LeavesTheFileAndNoOtherAndIsGdusError(string? held)
    {
        if (held is not null)
        {
            File.WriteAllText(Target, held);
        }

        GduOutputFile file = new(Target, windows: false, new SystemScanFileSystem()) { NextNumber = () => 5, WriteBytes = WriteHalf };

        string line = $"write {Beside}: {SystemErrorReason.Of(new IOException("full", NoSpaceLeft), windows: false)}";
        Assert.AreEqual($"{line}\n{line}", Joined(file.Write(Export)));
        if (held is null)
        {
            Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));
        }
        else
        {
            AssertOnlyFileHolds(held);
        }
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void Write_DiskFullHalfWay_LeavesThePermissions()
    {
        const UnixFileMode Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead;
        File.WriteAllText(Target, "kept");
        File.SetUnixFileMode(Target, Mode);

        Assert.IsNotNull(new GduOutputFile(Target, windows: false, new SystemScanFileSystem()) { WriteBytes = WriteHalf }.Write(Export));

        Assert.AreEqual(Mode, File.GetUnixFileMode(Target));
    }

    // The name beside it is longer than a file system takes, so it is written in place.
    [TestMethod]
    [DataRow(4)]
    [DataRow(8)]
    [DataRow(20)]
    public void Write_NoFileCanBeMadeBesideIt_IsWrittenInPlace(int held)
    {
        string path = LongNamedFile(new string('x', held));

        Assert.IsNull(new GduOutputFile(path, windows: false, new SystemScanFileSystem()).Write(Export));

        Assert.AreEqual(Export, File.ReadAllText(path));
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    // gdu empties it first, and loses it.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Write_DiskFullInPlace_LeavesTheFile(bool writesHalf)
    {
        string path = LongNamedFile("kept");
        GduOutputFile file = new(path, windows: false, new SystemScanFileSystem())
        {
            WriteBytes = writesHalf ? WriteHalf : (_, _) => throw new IOException("full", NoSpaceLeft),
        };

        StringAssert.StartsWith(Joined(file.Write(Export)), $"write {EvaluatedLinkPath.Evaluate(path, new SystemScanFileSystem())}: ");

        Assert.AreEqual("kept", File.ReadAllText(path));
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void Write_FileTooLargeForTheFileSystem_IsGdusError()
    {
        GduOutputFile file = new(Target, windows: false, new SystemScanFileSystem()) { NextNumber = () => 5, WriteBytes = (_, _) => throw new ArgumentOutOfRangeException(nameof(file)) };

        Assert.AreEqual($"write {Beside}: file too large\nwrite {Beside}: file too large", Joined(file.Write(Export)));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Write_Bug_IsNotTakenForTheFileSystemsRefusal(bool isInPlace)
    {
        string path = isInPlace ? LongNamedFile("kept") : Target;
        GduOutputFile file = new(path, windows: false, new SystemScanFileSystem()) { WriteBytes = (_, _) => throw new InvalidOperationException() };

        Assert.ThrowsExactly<InvalidOperationException>(() => file.Write(Export));
    }

    [TestMethod]
    public void Write_Directory_IsGdusErrorAndPassesTheCheck()
    {
        Directory.CreateDirectory(Target);
        string line = $"opening output file: open {Target}: is a directory";

        Assert.IsNull(NewFile().CheckWritable());
        Assert.AreEqual($"{line}\n{line}", Joined(NewFile().Write(Export)));
        Assert.IsEmpty(Directory.GetFileSystemEntries(Target));
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the path specified.")]
    [DataRow(false, "is a directory")]
    public void Write_RootDirectory_IsGdusErrorOfEachSystem(bool windows, string reason)
    {
        string root = Path.GetPathRoot(_directory)!;
        string line = $"opening output file: open {root}: {reason}";

        Assert.AreEqual($"{line}\n{line}", Joined(new GduOutputFile(root, windows, new SystemScanFileSystem()).Write(Export)));
    }

    // Never opened before there is something to write: that would wait for the pipe's reader.
    [TestMethod]
    public void Write_PipeSocketOrDevice_IsWrittenInPlaceAndNotOpenedByTheCheck()
    {
        OutputFileDisk disk = new(Target) { See = _ => OutputFileDisk.Entry(ScanEntryKind.RegularFile) with { IsPipeSocketOrDevice = true } };
        GduOutputFile file = new(Target, windows: false, disk);
        string line = $"opening output file: open {Target}: no such file or directory";

        Assert.IsNull(file.CheckWritable());
        Assert.AreEqual($"{line}\n{line}", Joined(file.Write(Export)));
        Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));

        File.WriteAllText(Target, string.Empty);
        Assert.IsNull(file.Write(Export));
        AssertOnlyFileHolds(Export);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("NUL")]
    [DataRow(@"\\.\NUL")]
    [DataRow("nul")]
    public void Write_WindowsNulDevice_IsWrittenTo(string path)
    {
        GduOutputFile file = new(path, windows: true, new SystemScanFileSystem());

        Assert.IsNull(file.CheckWritable());
        Assert.IsNull(file.Write(Export));
    }

    // In the working directory, as a name of only spaces after a directory is another path.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Write_NameOfOnlySpacesOnWindows_IsGdusError()
    {
        GduOutputFile file = new(" ", windows: true, new SystemScanFileSystem()) { NextNumber = () => 880 };

        Assert.IsNull(file.CheckWritable());
        Assert.AreEqual(@"writing output file: rename .\. .880.tmp  : The system cannot find the path specified.", Joined(file.Write(Export)));
        Assert.IsFalse(File.Exists(". .880.tmp"));
    }

    // The C library would take what is before the NUL for the path, here a file or a link to one.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CheckWritableAndWrite_NulInThePath_AreGosErrorAndLeaveTheFileBeforeIt(bool windows)
    {
        File.WriteAllText(Target, "kept");
        GduOutputFile file = new(Target + "\0x", windows, new SystemScanFileSystem()) { NextNumber = () => 5 };
        string expected = $"opening output file: open {Path.Join(Path.GetDirectoryName(Target), ".out.json\0x.5.tmp")}: invalid argument";

        Assert.AreEqual(expected, file.CheckWritable());
        Assert.AreEqual(expected, Joined(file.Write(Export)));
        AssertOnlyFileHolds("kept");
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Write_NulAfterTheNameOfALink_LeavesWhatTheLinkLeadsTo()
    {
        File.WriteAllText(Target, "kept");
        string link = Path.Join(_directory, "link");
        File.CreateSymbolicLink(link, "out.json");
        GduOutputFile file = new(link + "\0x", windows: false, new SystemScanFileSystem());

        Assert.IsNotNull(file.CheckWritable());
        Assert.IsNotNull(file.Write(Export));
        Assert.AreEqual("kept", File.ReadAllText(Target));
    }

    [TestMethod]
    public void Write_LinkThatLeadsNowhere_IsReplaced()
    {
        File.WriteAllText(Target, "the link");
        OutputFileDisk disk = new(Target) { See = _ => OutputFileDisk.Entry(ScanEntryKind.SymbolicLink), LinkText = LinkAtTarget("none") };
        GduOutputFile file = new(Target, windows: false, disk);

        Assert.IsNull(file.CheckWritable());
        Assert.IsNull(file.Write(Export));

        AssertOnlyFileHolds(Export);
    }

    [TestMethod]
    public void Write_LinkToAFile_ReplacesTheFileItLeadsTo()
    {
        string real = Path.Join(Path.GetDirectoryName(Target), "real");
        File.WriteAllText(Target, "the link");
        File.WriteAllText(real, "old");

        Assert.IsNull(new GduOutputFile(Target, windows: false, new OutputFileDisk(Target) { LinkText = LinkAtTarget("real") }).Write(Export));

        Assert.AreEqual("the link", File.ReadAllText(Target));
        Assert.AreEqual(Export, File.ReadAllText(real));
    }

    [TestMethod]
    [DataRow(ScanEntryKind.Directory, "opening output file: open {0}: is a directory", "link")]
    [DataRow(ScanEntryKind.RegularFile, null, Export)]
    public void Write_LinkNoPathIsKnownFor_IsWrittenThrough(ScanEntryKind leadsTo, string? error, string content)
    {
        File.WriteAllText(Target, "link");
        OutputFileDisk disk = new(Target)
        {
            See = _ => OutputFileDisk.Entry(ScanEntryKind.SymbolicLink),
            LinkText = LinkAtTarget("name\uDC80"),
            LinkTarget = OutputFileDisk.Entry(leadsTo),
        };
        GduOutputFile file = new(Target, windows: false, disk);

        Assert.IsNull(file.CheckWritable());
        string? line = error?.Replace("{0}", Target, StringComparison.Ordinal);
        Assert.AreEqual(line is null ? null : $"{line}\n{line}", Joined(file.Write(Export)));
        AssertOnlyFileHolds(content);
    }

    // As /dev/stdout does to a pipe.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Write_LinkToAnOpenFile_IsWrittenThrough()
    {
        File.WriteAllText(Target, "longer than the export");
        OutputFileDisk disk = new(Target)
        {
            See = _ => OutputFileDisk.Entry(ScanEntryKind.SymbolicLink),
            LinkText = path => path == Target ? "/proc/7/fd/1" : path == "/proc/7/fd/1" ? "pipe:[9]" : null,
        };

        Assert.IsNull(new GduOutputFile(Target, windows: false, disk).Write(Export));

        AssertOnlyFileHolds(Export);
    }

    // On Windows an absolute link leads to a drive, so the path is itself in the directory of descriptors.
    [TestMethod]
    public void CheckWritable_OpenFilesDescriptor_IsNotOpened()
    {
        string path = $"{Path.DirectorySeparatorChar}proc{Path.DirectorySeparatorChar}x{Path.DirectorySeparatorChar}fd{Path.DirectorySeparatorChar}1";
        OutputFileDisk disk = new(path)
        {
            IsWindows = false,
            See = _ => OutputFileDisk.Entry(ScanEntryKind.SymbolicLink),
            LinkText = text => text.EndsWith("1", StringComparison.Ordinal) ? "pipe:[9]" : null,
        };

        Assert.IsNull(new GduOutputFile(path, windows: false, disk).CheckWritable());
    }

    [TestMethod]
    public void Write_PipePutThereDuringTheWrite_IsKeptAndNoOtherFileIsLeft()
    {
        File.WriteAllText(Target, "kept");
        OutputFileDisk disk = new(Target);
        GduOutputFile file = new(Target, windows: false, disk)
        {
            NextNumber = () => 5,
            WriteBytes = (_, _) => disk.See = _ => OutputFileDisk.Entry(ScanEntryKind.RegularFile) with { IsPipeSocketOrDevice = true },
        };

        Assert.AreEqual($"writing output file: rename {Beside} {Target}: it is not a regular file", Joined(file.Write(Export)));

        AssertOnlyFileHolds("kept");
    }

    // The look finds nothing and the renaming a file.
    [TestMethod]
    public void Write_RenamingFails_IsGdusErrorOnceAndKeepsTheFile()
    {
        File.WriteAllText(Target, "kept");
        OutputFileDisk disk = new(Target) { See = _ => null };

        string? error = Joined(new GduOutputFile(Target, windows: false, disk) { NextNumber = () => 5 }.Write(Export));

        StringAssert.StartsWith(error, $"writing output file: rename {Beside} {Target}: ");
        Assert.DoesNotContain("\n", error!);
        AssertOnlyFileHolds("kept");
    }

    [TestMethod]
    public void Write_TemporaryNameTaken_TakesAnotherAndLeavesThatFile()
    {
        Queue<uint> numbers = new([5, 5, 6]);
        File.WriteAllText(Beside, "theirs");

        Assert.IsNull(new GduOutputFile(Target, windows: false, new SystemScanFileSystem()) { NextNumber = numbers.Dequeue }.Write(Export));

        Assert.IsEmpty(numbers);
        Assert.AreEqual("theirs", File.ReadAllText(Beside));
        Assert.AreEqual(Export, File.ReadAllText(Target));
        Assert.HasCount(2, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Write_LinkAtTheTemporaryName_IsNotFollowed()
    {
        Queue<uint> numbers = new([5, 6]);
        string victim = Path.Join(_directory, "victim");
        File.WriteAllText(victim, "theirs");
        File.CreateSymbolicLink(Beside, "victim");

        Assert.IsNull(new GduOutputFile(Target, windows: false, new SystemScanFileSystem()) { NextNumber = numbers.Dequeue }.Write(Export));

        Assert.AreEqual("theirs", File.ReadAllText(victim));
        Assert.AreEqual("victim", new FileInfo(Beside).LinkTarget);
    }

    [TestMethod]
    public void CheckWritable_EveryTemporaryNameTaken_GivesUp()
    {
        int tried = 0;
        File.WriteAllText(Beside, "theirs");
        GduOutputFile file = new(Target, windows: false, new SystemScanFileSystem())
        {
            NextNumber = () =>
            {
                tried++;
                return 5;
            },
        };

        StringAssert.StartsWith(file.CheckWritable(), $"opening output file: open {Beside}: ");

        Assert.AreEqual(10_000, tried);
        Assert.AreEqual("theirs", File.ReadAllText(Beside));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void CheckWritable_FileHeldByAnotherProgram_IsGdusError()
    {
        File.WriteAllText(Target, "kept");
        using FileStream held = new(Target, FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.AreEqual(
            $"opening output file: open {Target}: The process cannot access the file because it is being used by another process.",
            new GduOutputFile(Target, windows: true, new SystemScanFileSystem()).CheckWritable());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Write_FileHeldByAnotherProgramThatSharesWriting_IsGdusErrorAndKeepsTheFile()
    {
        File.WriteAllText(Target, "kept");
        using (FileStream held = new(Target, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            GduOutputFile file = new(Target, windows: true, new SystemScanFileSystem()) { NextNumber = () => 5 };

            Assert.IsNull(file.CheckWritable());
            Assert.AreEqual($"writing output file: rename {Beside} {Target}: Access is denied.", Joined(file.Write(Export)));
        }

        AssertOnlyFileHolds("kept");
    }

    [TestMethod]
    public void CheckWritableAndWrite_SideEffectsRefused_LeaveNothingBehind()
    {
        GduOutputFile file = new(Target, windows: false, new SystemScanFileSystem()) { NextNumber = () => throw new InvalidOperationException("A file was about to be made.") };
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => file.CheckWritable());
        Assert.ThrowsExactly<SideEffectRefusedException>(() => file.Write(Export));

        Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void Run_ExportThatCannotBeWritten_NamesWhereItCameFrom()
    {
        string database = Path.Join(Path.GetDirectoryName(Target), "x.sqlite");
        Directory.CreateDirectory(Target);
        string line = $"opening output file: open {Target}: is a directory";
        GduTestMachine machine = new();

        Assert.AreEqual((1, string.Empty, $"Error: scanning dir: {line}\n{line}\n"), machine.Run("-np", "--db", database, "-o", Target, "t"));
        Assert.AreEqual((1, string.Empty, $"Error: reading stored analysis: {line}\n{line}\n"), machine.Run("-np", "--db", database, "-r", "-o", Target, "t"));
    }

    [TestMethod]
    public void Run_SideEffectsRefused_MakesNoFile()
    {
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => new GduTestMachine().Run("-np", "-o", Target, "t"));

        Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void IsFileFailure_Exception_IsTrueOnlyForTheFileSystemRefusing()
    {
        Assert.IsTrue(GduOutputFile.IsFileFailure(new IOException()));
        Assert.IsTrue(GduOutputFile.IsFileFailure(new UnauthorizedAccessException()));
        Assert.IsFalse(GduOutputFile.IsFileFailure(new InvalidOperationException()));
    }

    private static string? Joined(IReadOnlyList<string>? lines) => lines is null ? null : string.Join('\n', lines);

    private static void WriteHalf(FileStream file, ReadOnlyMemory<byte> bytes)
    {
        file.Write(bytes.Span[..(bytes.Length / 2)]);
        throw new IOException("full", NoSpaceLeft);
    }

    private GduOutputFile NewFile() => new(Target, windows: false, new SystemScanFileSystem());

    private Func<string, string?> LinkAtTarget(string text) => path => path == Target ? text : null;

    private string LongNamedFile(string content)
    {
        string path = Path.Join(_directory, new string('a', 250));
        File.WriteAllText(path, content);
        return path;
    }

    private void AssertOnlyFileHolds(string content)
    {
        Assert.AreEqual(Path.GetFileName(Target), Path.GetFileName(Directory.GetFileSystemEntries(_directory).Single()));
        Assert.AreEqual(content, File.ReadAllText(Target));
    }
}
