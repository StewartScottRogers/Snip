using System.Buffers.Binary;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
using Snip.Gdu.Storage.Sqlite;

namespace Snip.Gdu.Storage;

/// <summary>The databases are files in a temporary directory; the scanned trees are built in memory under /r.</summary>
[TestClass]
public sealed class ScanDatabaseTests : IDisposable
{
    private const string OtherVersion = "reading stored analysis: the database was written by another version of gdu, scan again to replace it";
    private const string Malformed = "database disk image is malformed (11)";

    private static readonly DateTimeOffset Modified = new(2024, 5, 6, 7, 8, 9, 500, TimeSpan.Zero);

    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-storage-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void StoreScan_Tree_LoadsBackAsStored()
    {
        ScanDatabase database = Prepared();

        ScanOutcome stored = database.StoreScan(Entry("/r"), () => Outcome(SmallTree()));
        ScanOutcome loaded = database.Load("/r");

        const string Expected =
            """
            [{"name":"/r","dsize":4,"gdu_asize":642,"gdu_dsize":264,"items":7,"mtime":1714979289},
            [{"name":"bad","gdu_asize":512,"gdu_dsize":0,"items":1,"mtime":1714979289,"read_error":true}
            ],
            [{"name":"d","dsize":4,"gdu_asize":20,"gdu_dsize":44,"items":2,"mtime":1714979289},
            {"name":"g","asize":20,"dsize":40,"mtime":1714979289}],
            {"name":"h1","asize":100,"dsize":200,"mtime":1714979289,"ino":77,"hlnkc":true},
            {"name":"h2","mtime":1714979289,"ino":77,"hlnkc":true},
            {"name":"link","asize":10,"dsize":16,"mtime":1714979289,"notreg":true}]]

            """;
        Assert.AreEqual(Expected.ReplaceLineEndings("\n"), Export(stored));
        Assert.AreEqual(Expected.ReplaceLineEndings("\n"), Export(loaded));
        Assert.AreEqual("/r/d/g", ((DiskDirectory)((DiskDirectory)loaded.Root!).Children[1]).Children[0].FullPath);
        CollectionAssert.AreEqual(new[] { "a warning" }, stored.Warnings.ToArray());
        Assert.IsEmpty(loaded.Warnings);
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    /// <summary>Enough rows for interior pages, a path long enough for overflow pages, and a name Windows allows that has no UTF-8 form.</summary>
    [TestMethod]
    public void StoreScan_ManyFilesUnderALongPath_LoadsBack()
    {
        string root = "/" + string.Concat(Enumerable.Repeat("long/", 2000)) + "r";
        DiskDirectory tree = new(root, Entry(root));
        for (int index = 0; index < 5000; index++)
        {
            tree.Add(File($"{root}/file{index:D5}", index));
        }

        tree.Add(File($"{root}/half\uD800", 1));
        DiskUsageTotals.Compute(tree, filteringFiles: false);
        ScanDatabase database = Prepared();

        database.StoreScan(Entry(root), () => Outcome(tree));
        DiskDirectory loaded = (DiskDirectory)database.Load(root).Root!;

        Assert.HasCount(5001, loaded.Children);
        Assert.AreEqual(tree.ApparentSize, loaded.ApparentSize);
        Assert.AreEqual("file04321", loaded.Children[4321].Name);
        Assert.AreEqual(4321, loaded.Children[4321].ApparentSize);
        Assert.AreEqual("half\uFFFD", loaded.Children[5000].Name);
    }

    [TestMethod]
    public void StoreScan_NamesThatAreNotUtf8_LoadBackApart()
    {
        DiskDirectory tree = new("/r", Entry("/r"));
        string[] names = ["x\uDC80", "x\uFFFD", "x\uDCFE", "x\uDCFF"];
        foreach (string name in names)
        {
            tree.Add(File("/r/" + name, 1));
        }

        DiskUsageTotals.Compute(tree, filteringFiles: false);
        ScanDatabase database = Prepared();

        DiskDirectory stored = (DiskDirectory)database.StoreScan(Entry("/r"), () => Outcome(tree)).Root!;
        DiskDirectory loaded = (DiskDirectory)database.Load("/r").Root!;

        CollectionAssert.AreEqual(names, stored.Children.Select(child => child.Name).ToArray());
        CollectionAssert.AreEqual(names, loaded.Children.Select(child => child.Name).ToArray());
    }

    [TestMethod]
    public void StoreScan_VeryDeepTree_NeedsNoStackForItsDepth()
    {
        const int Levels = 5000;
        DiskItem tree = File("/f", 7);
        for (int level = 0; level < Levels; level++)
        {
            DiskDirectory holder = new("d", Entry("/d"));
            holder.Add(tree);
            tree = holder;
        }

        DiskUsageTotals.Compute(tree, filteringFiles: false);
        ScanDatabase database = Prepared();
        ScanOutcome? stored = null;
        ScanOutcome? loaded = null;
        Thread thread = new(
            () =>
            {
                stored = database.StoreScan(Entry("/d"), () => Outcome((DiskDirectory)tree));
                loaded = database.Load("/d");
            },
            256 * 1024);

        thread.Start();
        thread.Join();

        DiskItem deepest = loaded!.Root!;
        while (deepest is DiskDirectory directory)
        {
            deepest = directory.Children[0];
        }

        Assert.AreEqual((Levels + 1L, Levels + 1L, 7L), (stored!.Root!.ItemCount, loaded.Root!.ItemCount, loaded.Root.ApparentSize));
        Assert.AreEqual(string.Concat(Enumerable.Repeat("/d", Levels)) + "/f", deepest.FullPath);
    }

    [TestMethod]
    public void StoreScan_FileSystemRoot_KeepsChildPathsClean()
    {
        DiskDirectory tree = new("/", Entry("/"));
        tree.Add(File("/f", 1));
        ScanDatabase database = Prepared();

        ScanOutcome stored = database.StoreScan(Entry("/"), () => Outcome(tree));

        Assert.AreEqual("/f", ((DiskDirectory)stored.Root!).Children[0].FullPath);
    }

    [TestMethod]
    public void StoreScan_FileOrNothingAtTheRoot_StoresNothing()
    {
        ScanDatabase database = Prepared();
        ScanOutcome scanned = new(null, "no root", []);

        Assert.AreSame(scanned, database.StoreScan(null, () => scanned));
        Assert.AreSame(scanned, database.StoreScan(Entry("/r", ScanEntryKind.RegularFile), () => scanned));
        Assert.AreEqual("reading stored analysis: the database holds no analysis of /r", database.Load("/r").Error);
    }

    [TestMethod]
    public void StoreScan_ScanDoesNotFinish_LeavesTheAnalysisIncomplete()
    {
        ScanDatabase database = Prepared();

        database.StoreScan(Entry("/r"), () => new ScanOutcome(null, "gone", []));

        Assert.AreEqual("reading stored analysis: /r: the stored analysis is incomplete, scan again", database.Load("/r").Error);
    }

    [TestMethod]
    public void StoreScan_DatabaseCannotBeWritten_StillGivesTheTree()
    {
        ScanDatabase database = Prepared();
        System.IO.File.Delete(DatabasePath);
        Directory.CreateDirectory(DatabasePath);

        ScanOutcome stored = database.StoreScan(Entry("/r"), () => Outcome(SmallTree()));

        Assert.AreEqual(642, stored.Root!.ApparentSize);
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void Load_AnotherPath_NamesTheOneItHolds()
    {
        ScanDatabase database = Prepared();
        database.StoreScan(Entry("/r"), () => Outcome(SmallTree()));

        Assert.AreEqual("reading stored analysis: the database holds no analysis of /r/d, it holds the analysis of /r", database.Load("/r/d").Error);
    }

    [TestMethod]
    [DataRow("stopped", null)]
    [DataRow("weird", OtherVersion)]
    public void Load_State_DecidesAsGdu(string state, string? error)
    {
        ScanDatabase database = Prepared();
        Write(stream => GduSqliteDatabase.Write(stream, new AnalysisRecord("/r", state), [Item(1, null, "r", flag: "")]));

        ScanOutcome loaded = database.Load("/r");

        Assert.AreEqual(error, loaded.Error);
        Assert.AreEqual(error is null, loaded.Root is not null);
    }

    [TestMethod]
    public void Load_DirectoriesNestedVeryDeep_AreRead()
    {
        const int Depth = 20000;
        ScanDatabase database = Prepared();
        StoredItem[] nested = [.. Enumerable.Range(1, Depth).Select(id => Item(id, id == 1 ? null : id - 1, string.Empty))];
        Write(stream => GduSqliteDatabase.Write(stream, new AnalysisRecord("/r", AnalysisRecord.Complete), nested));

        Assert.HasCount(1, ((DiskDirectory)database.Load("/r").Root!).Children);
    }

    [TestMethod]
    public void Load_NoRootRow_FailsAsGdusQuery()
    {
        ScanDatabase database = Prepared();
        Write(stream => GduSqliteDatabase.Write(stream, new AnalysisRecord("/r", AnalysisRecord.Complete), []));

        Assert.AreEqual("reading stored analysis: sql: no rows in result set", database.Load("/r").Error);
    }

    /// <summary>A parent, name or flag of the wrong type, each in a row that is otherwise gdu's.</summary>
    [TestMethod]
    [DataRow(1, "r")]
    [DataRow(2, 1L)]
    [DataRow(9, null)]
    public void Load_ColumnOfAnotherType_IsMalformed(int column, object? value)
    {
        ScanDatabase database = Prepared();
        object?[] row = [null, null, "r", 1L, 0L, 0L, 0L, 1L, 0L, " "];
        row[column] = value;
        byte[] analysis = SqliteRecord.Encode("analysis", new AnalysisRecord("/r", AnalysisRecord.Complete).ToJson());
        WriteTables(("metadata", [(1, analysis)]), ("items", [(1, SqliteRecord.Encode(row))]));

        Assert.AreEqual("reading stored analysis: " + Malformed, database.Load("/r").Error);
    }

    [TestMethod]
    [DataRow("/r", OtherVersion)]
    [DataRow("/s", "reading stored analysis: the database holds no analysis of /s")]
    public void Load_NoRecordOfTheAnalysis_IsAnOlderGdusForThatPathOnly(string path, string error)
    {
        ScanDatabase database = Prepared();
        WriteTables(("metadata", [(1, SqliteRecord.Encode("top_dir_path", "/r"))]), ("items", [(1, ItemRecord())]));

        Assert.AreEqual(error, database.Load(path).Error);
    }

    [TestMethod]
    public void Load_NoRecordAndNoRows_HoldsNoAnalysis()
    {
        ScanDatabase database = Prepared();
        WriteTables(("metadata", [(1, SqliteRecord.Encode("top_dir_path", "/r"))]));

        Assert.AreEqual("reading stored analysis: the database holds no analysis of /r", database.Load("/r").Error);
    }

    [TestMethod]
    public void Load_RecordIsNotGdus_IsAnotherVersion()
    {
        ScanDatabase database = Prepared();
        WriteTables(("metadata", [(1, SqliteRecord.Encode("analysis", "junk"))]));

        Assert.AreEqual(OtherVersion, database.Load("/r").Error);
    }

    [TestMethod]
    public void Load_RowNotOfGdusTable_IsMalformed()
    {
        ScanDatabase database = Prepared();
        byte[] analysis = SqliteRecord.Encode("analysis", new AnalysisRecord("/r", AnalysisRecord.Complete).ToJson());
        WriteTables(("metadata", [(1, analysis)]), ("items", [(1, SqliteRecord.Encode("one"))]));

        Assert.AreEqual("reading stored analysis: " + Malformed, database.Load("/r").Error);

        WriteTables(("metadata", [(1, SqliteRecord.Encode("one"))]));

        Assert.AreEqual("reading stored analysis: reading the database: " + Malformed, database.Load("/r").Error);
    }

    [TestMethod]
    public void Prepare_NothingThere_CreatesAnEmptyDatabaseAndItsDirectories()
    {
        string path = Path.Join(_directory, "new", "sub", "x.sqlite");

        Assert.IsNull(At(path).Prepare(replace: false));

        Assert.AreEqual(5 * SqlitePageWriter.PageSize, new FileInfo(path).Length);
        Assert.AreEqual("reading stored analysis: the database holds no analysis of /r", At(path).Load("/r").Error);
    }

    [TestMethod]
    public void Prepare_NotReplacing_KeepsWhatTheDatabaseHolds()
    {
        ScanDatabase database = Prepared();
        database.StoreScan(Entry("/r"), () => Outcome(SmallTree()));

        Assert.IsNull(database.Prepare(replace: false));
        Assert.IsNotNull(database.Load("/r").Root);

        Assert.IsNull(database.Prepare(replace: true));
        Assert.IsNull(database.Load("/r").Root);
    }

    [TestMethod]
    public void Prepare_EmptyFile_BecomesADatabase()
    {
        System.IO.File.WriteAllBytes(DatabasePath, []);

        Assert.IsNull(At(DatabasePath).Prepare(replace: false));

        Assert.AreEqual(5 * SqlitePageWriter.PageSize, new FileInfo(DatabasePath).Length);
    }

    [TestMethod]
    [DataRow("SQLite", "it is not an SQLite database")]
    [DataRow("something longer than the magic string", "it is not an SQLite database")]
    [DataRow("SQLite format 3\0", Malformed)]
    public void Prepare_FileIsNoDatabase_IsRefusedAndKept(string content, string reason)
    {
        System.IO.File.WriteAllText(DatabasePath, content);

        Assert.AreEqual($"refusing to use {DatabasePath} as the database: {reason}", At(DatabasePath).Prepare(replace: true));
        Assert.AreEqual(content, System.IO.File.ReadAllText(DatabasePath));
    }

    [TestMethod]
    public void Prepare_Directory_IsRefused() =>
        Assert.AreEqual($"refusing to use {_directory} as the database: it is not a regular file", At(_directory).Prepare(replace: true));

    [TestMethod]
    public void Prepare_ForeignTable_IsRefused()
    {
        WriteTables(("items", []), ("sqlite_stat1", []), ("foo", []));

        Assert.AreEqual(
            $"refusing to use {DatabasePath} as the database: it holds the table \"foo\", which gdu does not create",
            At(DatabasePath).Prepare(replace: true));
    }

    [TestMethod]
    public void Prepare_FileInUse_IsRefusedWithTheOpenError()
    {
        System.IO.File.WriteAllText(DatabasePath, "x");
        using FileStream open = new(DatabasePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        StringAssert.StartsWith(At(DatabasePath).Prepare(replace: true), $"refusing to use {DatabasePath} as the database: open {DatabasePath}: ");
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the path specified.")]
    [DataRow(false, "not a directory")]
    public void Prepare_FileWhereADirectoryIsNeeded_FailsAsGo(bool windows, string reason)
    {
        string file = Path.Join(_directory, "file");
        System.IO.File.WriteAllText(file, "x");
        ScanDatabase database = new(Path.Join(file, "sub", "x.sqlite"), windows, '/');

        Assert.AreEqual(
            $"creating sqlite analyzer: failed to create parent directory for SQLite database: mkdir {file}: {reason}",
            database.Prepare(replace: true));
    }

    [TestMethod]
    public void CreateEmpty_DirectoryInItsPlace_CannotBeOpened() =>
        Assert.AreEqual("creating sqlite analyzer: unable to open database file (14)", At(_directory).CreateEmpty());

    [TestMethod]
    [DataRow(true, "Access is denied.")]
    [DataRow(false, "permission denied")]
    public void Remove_DirectoryInItsPlace_FailsAsGo(bool windows, string reason) =>
        Assert.AreEqual($"removing the previous database: remove {_directory}: {reason}", new ScanDatabase(_directory, windows, '/').Remove());

    /// <summary>Only Windows refuses to remove a file that another program has open without sharing its removal.</summary>
    [TestMethod]
    public void Prepare_PreviousDatabaseCannotBeRemoved_SaysSo()
    {
        ScanDatabase database = Prepared();
        using FileStream open = new(DatabasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        string? error = database.Prepare(replace: true);

        Assert.AreEqual(OperatingSystem.IsWindows(), error?.StartsWith($"removing the previous database: remove {DatabasePath}: ", StringComparison.Ordinal) ?? false);
    }

    [TestMethod]
    public void DirectoryFailure_NoFileInTheWay_NamesTheDirectory()
    {
        ScanDatabase database = new(Path.Join("none", "x.sqlite"), windows: false, '/');

        Assert.AreEqual("mkdir none: permission denied", database.DirectoryFailure(new UnauthorizedAccessException()));
    }

    [TestMethod]
    public void IsFileFailure_ExceptionOfAnotherKind_IsNotOne() => Assert.IsFalse(ScanDatabase.IsFileFailure(new InvalidOperationException()));

    [TestMethod]
    public void ParentOf_FileSystemRoot_IsItself()
    {
        string root = Path.GetPathRoot(_directory)!;

        Assert.AreEqual(root, ScanDatabase.ParentOf(root));
    }

    [TestMethod]
    public void MissingError_Path_SaysWhatIsMissing()
    {
        string file = Path.Join(_directory, "file");
        System.IO.File.WriteAllText(file, "x");

        Assert.IsNull(ScanDatabase.MissingError(file, windows: false));
        Assert.AreEqual($"reading the database: stat {file}2: no such file or directory", ScanDatabase.MissingError(file + "2", windows: false));
        Assert.AreEqual($"reading the database: stat {file}/x: not a directory", ScanDatabase.MissingError(file + "/x", windows: false));
        Assert.AreEqual($"reading the database: GetFileAttributesEx {file}2: The system cannot find the file specified.", ScanDatabase.MissingError(file + "2", windows: true));
    }

    [TestMethod]
    [DataRow(true, "CreateFile", "The system cannot find the file specified.")]
    [DataRow(false, "stat", "no such file or directory")]
    public void MissingError_BrokenLink_SaysWhatItsTargetMisses(bool windows, string call, string reason)
    {
        string link = Path.Join(_directory, "link");
        AlteredScanFileSystem disk = new()
        {
            IsWindows = windows,
            See = entry => entry ?? new ScanEntry("link", link, ScanEntryKind.SymbolicLink, 4, 0, Modified),
            LinkText = path => path == link ? "none" : null,
        };

        Assert.AreEqual($"reading the database: {call} {link}: {reason}", ScanDatabase.MissingError(link, windows, disk));
    }

    [TestMethod]
    [DataRow(" ", true, "GetFileAttributesEx", "The system cannot find the path specified.")]
    [DataRow("a\0b", true, "GetFileAttributesEx", "invalid argument")]
    [DataRow("a\0b", false, "stat", "invalid argument")]
    public void PathNoFileCanHave_IsNoDatabaseToReadOrMake(string path, bool windows, string call, string reason)
    {
        Assert.AreEqual($"reading the database: {call} {path}: {reason}", ScanDatabase.MissingError(path, windows));
        Assert.AreEqual("creating sqlite analyzer: unable to open database file (14)", new ScanDatabase(path, windows, '/').Prepare(replace: true));
        Assert.AreEqual("creating sqlite analyzer: unable to open database file (14)", new ScanDatabase(path, windows, '/').Prepare(replace: false));
    }

    // The C library would take what is before the NUL for the path.
    [TestMethod]
    public void Prepare_NulAfterTheNameOfAFile_KeepsTheFile()
    {
        System.IO.File.WriteAllText(DatabasePath, string.Empty);

        Assert.IsNotNull(new ScanDatabase(DatabasePath + "\0", OperatingSystem.IsWindows(), '/').Prepare(replace: true));

        Assert.AreEqual(string.Empty, System.IO.File.ReadAllText(DatabasePath));
        Assert.HasCount(1, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void MissingError_NulDevice_IsLeftToTheCheckOnWindowsAlone()
    {
        Assert.IsNull(ScanDatabase.MissingError("NUL", windows: true, new AlteredScanFileSystem { IsWindows = true, See = _ => null }));
        Assert.IsNotNull(ScanDatabase.MissingError("NUL", windows: false, new AlteredScanFileSystem { IsWindows = false, See = _ => null }));
    }

    [TestMethod]
    [DataRow("x.badger", true)]
    [DataRow("x.badger.sqlite", false)]
    public void IsBadger_Path_GoesByItsEnding(string path, bool expected) => Assert.AreEqual(expected, ScanDatabase.IsBadger(path));

    /// <summary>A damaged file never raises anything but a malformed answer, and never keeps the reader busy.</summary>
    [TestMethod]
    public void Load_AnyByteChanged_LoadsOrFails()
    {
        ScanDatabase database = Prepared();
        database.StoreScan(Entry("/r"), () => Outcome(SmallTree()));
        byte[] whole = System.IO.File.ReadAllBytes(DatabasePath);
        foreach (byte value in new byte[] { 0x00, 0x05, 0x7F, 0xFF })
        {
            for (int offset = 0; offset < whole.Length; offset++)
            {
                byte[] damaged = [.. whole];
                damaged[offset] = value;
                using MemoryStream stream = new(damaged);
                try
                {
                    SqliteDatabaseReader reader = new(stream);
                    GduSqliteDatabase.ReadMetadata(reader);
                    new StoredTree(GduSqliteDatabase.ReadItems(reader), '/').Build("/r");
                }
                catch (SqliteCorruptException failure)
                {
                    Assert.AreEqual(Malformed, failure.Message);
                }
            }
        }
    }

    private string DatabasePath => Path.Join(_directory, "x.sqlite");

    private static ScanDatabase At(string path) => new(path, OperatingSystem.IsWindows(), '/');

    private static ScanEntry Entry(string path, ScanEntryKind kind = ScanEntryKind.Directory, long size = 0, long usage = 0) =>
        new(path[(path.LastIndexOf('/') + 1)..], path, kind, size, usage, Modified);

    private static DiskFile File(string path, long size) =>
        new(path[(path.LastIndexOf('/') + 1)..], Entry(path, ScanEntryKind.RegularFile, size, size * 2));

    private static ScanOutcome Outcome(DiskDirectory root) => new(root, null, ["a warning"]);

    private static StoredItem Item(long id, long? parent, string name, string flag = " ") =>
        new(id, parent, name, true, 0, 0, 0, 1, 0, flag.Length > 0 ? flag[0] : ' ');

    private static byte[] ItemRecord() => SqliteRecord.Encode(null, null, "r", 1L, 0L, 0L, 0L, 1L, 0L, string.Empty);

    private static DiskDirectory SmallTree()
    {
        DiskDirectory root = new("/r", Entry("/r", usage: 4));
        foreach (string name in new[] { "h1", "h2" })
        {
            root.Add(new DiskFile(name, Entry("/r/" + name, ScanEntryKind.RegularFile, 100, 200) with { Device = 7, Inode = 77, LinkCount = 2 }));
        }

        root.Add(new DiskFile("link", Entry("/r/link", ScanEntryKind.SymbolicLink, 10, 16)) { SymlinkTarget = "h1" });
        DiskDirectory unreadable = new("bad", Entry("/r/bad"));
        unreadable.MarkUnreadable("denied");
        root.Add(unreadable);
        DiskDirectory directory = new("d", Entry("/r/d", usage: 4));
        directory.Add(File("/r/d/g", 20));
        root.Add(directory);
        DiskUsageTotals.Compute(root, filteringFiles: false);
        return root;
    }

    private static string Export(ScanOutcome outcome)
    {
        Assert.IsTrue(JsonExportAttributes.TryParse(string.Empty, out JsonExportAttributes? attributes, out _));
        string export = JsonAnalysisWriter.Write((DiskDirectory)outcome.Root!, attributes!, TimeProvider.System);
        return export[(export.IndexOf('\n') + 1)..];
    }

    private ScanDatabase Prepared()
    {
        ScanDatabase database = At(DatabasePath);
        Assert.IsNull(database.Prepare(replace: true));
        return database;
    }

    private void Write(Action<Stream> write)
    {
        using FileStream file = new(DatabasePath, FileMode.Create);
        write(file);
    }

    // A database with any tables, each row given by its rowid and record.
    private void WriteTables(params (string Name, (long RowId, byte[] Record)[] Rows)[] tables) => Write(stream =>
    {
        // The header gdu's own writer gives, with another schema on its page.
        GduSqliteDatabase.Write(stream, null, []);
        SqlitePageWriter pages = new(stream);
        SqliteTreeWriter trees = new(pages);
        SqlitePageCells schema = new(SqliteFormat.TableLeaf, SqliteFormat.HeaderLength);
        foreach ((int index, (string name, (long, byte[])[] rows)) in tables.Index())
        {
            schema.TryAdd(trees.TableLeafCell(index, SqliteRecord.Encode("table", name, name, (long)trees.WriteTable(rows), string.Empty)));
        }

        byte[] header = new byte[SqliteFormat.HeaderLength];
        stream.Position = 0;
        stream.ReadExactly(header);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(28), pages.LastPage);
        byte[] first = schema.ToPage(0);
        header.CopyTo(first, 0);
        pages.WriteFirst(first);
    });
}
