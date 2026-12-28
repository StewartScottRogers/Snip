using System.Globalization;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;

namespace Snip.Gdu.Storage.Badger;

/// <summary>The directory a database lives in. The files are in a temporary directory.</summary>
[TestClass]
public sealed class BadgerDirectoryTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-badgerdir-").FullName;
    private readonly AlteredScanFileSystem _files = new();

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Database => Path.Join(_directory, "x.badger");

    [TestMethod]
    public void FindRefusal_WhatGdusCheckRefuses_SaysWhy()
    {
        Assert.IsNull(New().FindRefusal());
        Directory.CreateDirectory(Database);
        Assert.IsNull(New().FindRefusal());
        Put("LOCK", string.Empty);
        Assert.AreEqual("it is not a badger database", New().FindRefusal());
        Put("MANIFEST", string.Empty);
        Put("000001.sst", string.Empty);
        Put("KEYREGISTRY-REWRITE", string.Empty);
        Assert.IsNull(New().FindRefusal());
        Put("foo", string.Empty);
        Assert.AreEqual("foo is not a file of a badger database", New().FindRefusal());
    }

    [TestMethod]
    public void FindRefusal_AFileInItsPlaceOrADirectoryInside_SaysWhy()
    {
        File.WriteAllText(Database, "x");
        Assert.AreEqual("it is not a directory", New().FindRefusal());

        File.Delete(Database);
        Directory.CreateDirectory(Path.Join(Database, "000001.sst"));
        Assert.AreEqual("000001.sst is not a file of a badger database", New().FindRefusal());
    }

    [TestMethod]
    public void FindRefusal_DirectoryThatCannotBeListed_GivesTheReason()
    {
        _files.See = _ => new ScanEntry("x.badger", Database, ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch);

        Assert.IsNotNull(New().FindRefusal());
        Assert.IsNotNull(New().Empty());
    }

    [TestMethod]
    [DataRow("000001.sst", true)]
    [DataRow("7.vlog", true)]
    [DataRow("00001.mem", true)]
    [DataRow("KEYREGISTRY-REWRITE", true)]
    [DataRow("notes", false)]
    [DataRow(".mem", false)]
    [DataRow("1a.mem", false)]
    [DataRow("1.txt", false)]
    public void FindRefusal_FileName_GoesByGdusNames(string name, bool isBadgers)
    {
        Directory.CreateDirectory(Database);
        File.WriteAllText(Path.Join(Database, "MANIFEST"), "x");
        File.WriteAllText(Path.Join(Database, name), "x");

        string? refusal = new BadgerDirectory(Database, windows: false, _files).FindRefusal();

        Assert.AreEqual(isBadgers ? null : $"{name} is not a file of a badger database", refusal);
    }

    [TestMethod]
    public void Create_Missing_MakesTheDirectoriesAndAnEmptyManifestOnce()
    {
        BadgerDirectory directory = new(Path.Join(Database, "y.badger"), windows: false, _files);

        Assert.IsNull(directory.Create());
        Assert.IsNull(directory.Create());

        CollectionAssert.AreEqual(BadgerManifest.Empty(), File.ReadAllBytes(Path.Join(Database, "y.badger", "MANIFEST")));
    }

    [TestMethod]
    public void Create_BelowAFile_SaysWhy()
    {
        File.WriteAllText(Database, "x");

        Assert.IsNotNull(new BadgerDirectory(Path.Join(Database, "y.badger"), windows: false, _files).Create());
    }

    [TestMethod]
    public void Empty_Database_DeletesItsFilesAndKeepsTheDirectory()
    {
        Assert.IsNull(New().Empty());
        Directory.CreateDirectory(Database);
        Put("MANIFEST", string.Empty);
        Put("00001.mem", string.Empty);

        Assert.IsNull(New().Empty());

        Assert.IsEmpty(Directory.GetFileSystemEntries(Database));
    }

    [TestMethod]
    public void Empty_WithAForeignFile_DeletesNothing()
    {
        Directory.CreateDirectory(Database);
        Put("MANIFEST", string.Empty);
        Put("notes.txt", "mine");

        Assert.AreEqual("notes.txt is not a file of a badger database", New().Empty());

        Assert.HasCount(2, Directory.GetFileSystemEntries(Database));
    }

    [TestMethod]
    public void EmptyAndCreate_SideEffectsRefused_LeaveTheDatabase()
    {
        Directory.CreateDirectory(Database);
        Put("00001.mem", "x");
        Put("MANIFEST", "x");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => New().Empty());
        Assert.ThrowsExactly<SideEffectRefusedException>(() => New().Create());

        Assert.HasCount(2, Directory.GetFileSystemEntries(Database));
    }

    [TestMethod]
    public void IsInUse_LockHeld_IsTrueAndNothingIsDeleted()
    {
        Directory.CreateDirectory(Database);
        Put("MANIFEST", string.Empty);
        Put("LOCK", string.Empty);
        using FileStream held = new(Path.Join(Database, "LOCK"), FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.IsTrue(New().IsInUse());
        Assert.AreEqual("another process is using this badger database", New().Empty());
        Assert.HasCount(2, Directory.GetFileSystemEntries(Database));
    }

    [TestMethod]
    [DataRow(null, false, false, DisplayName = "no lock")]
    [DataRow("running", false, true, DisplayName = "a running process elsewhere")]
    [DataRow("running", true, false, DisplayName = "on Windows the handle tells, not the number")]
    [DataRow("2147483646\n", false, false, DisplayName = "a process that is gone")]
    [DataRow("junk", false, false, DisplayName = "no number")]
    public void IsInUse_LockFile_GoesByWhoWroteIt(string? content, bool windows, bool expected)
    {
        Directory.CreateDirectory(Database);
        if (content is not null)
        {
            Put("LOCK", content == "running" ? Environment.ProcessId.ToString(CultureInfo.InvariantCulture) + "\n" : content);
        }

        Assert.AreEqual(expected, new BadgerDirectory(Database, windows, _files).IsInUse());
    }

    private BadgerDirectory New() => new(Database, windows: false, _files);

    private void Put(string name, string content) => File.WriteAllText(Path.Join(Database, name), content);
}
