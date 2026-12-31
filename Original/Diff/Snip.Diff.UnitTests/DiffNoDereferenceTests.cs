using Snip.Walk;

namespace Snip.Diff;

// --no-dereference: a symbolic link is compared as itself (ADR-0597). Every expected line was measured with diff 3.12.
[TestClass]
public sealed class DiffNoDereferenceTests
{
    private static DiffRun Links() => new DiffRun()
        .With("f", "a\n").With("g", "b\n").With("empty", string.Empty)
        .Link("lf", "f").Link("lf2", "f").Link("lg", "g").Link("dang", "nowhere").Link("self", "self");

    private static (int, string, string) Compare(DiffRun run, params string[] arguments) => run.Run(["--no-dereference", .. arguments]);

    [TestMethod]
    [DataRow("lf", "lf2")]
    [DataRow("dang", "dang")]
    [DataRow("self", "self")]
    [DataRow("lf", "lf")]
    public void LinksWithTheSameWords_AreTheSame_AndNothingIsRead(string old, string @new)
    {
        Assert.AreEqual((0, string.Empty, string.Empty), Compare(Links(), old, @new));
        Assert.AreEqual((0, string.Empty, string.Empty), Compare(Links(), "-y", old, @new));
        Assert.AreEqual((0, $"Files {old} and {@new} are identical\n", string.Empty), Compare(Links(), "-s", old, @new));
    }

    [TestMethod]
    [DataRow("-u")]
    [DataRow("-q")]
    [DataRow("-l")]
    public void LinksWithOtherWords_AreSaidToDiffer_InEveryFormat(string option) =>
        Assert.AreEqual(
            (1, "Symbolic links 'lf' -> 'f' and 'lg' -> 'g' differ\n", string.Empty),
            Compare(Links(), option, "--label=A", "--label=B", "lf", "lg"));

    [TestMethod]
    public void NamesAndTargets_AreQuotedAsDiffQuotesThem()
    {
        DiffRun run = new DiffRun().Link("l'q", "a\"c\\d").Link("m", "n\nl");

        Assert.AreEqual("Symbolic links 'l\\'q' -> 'a\"c\\\\d' and 'm' -> 'n\\nl' differ\n", Compare(run, "l'q", "m").Item2);
    }

    [TestMethod]
    public void TwoFilesThatAreNoLinks_AreReadAsUsual() =>
        Assert.AreEqual((1, "1c1\n< a\n---\n> b\n", string.Empty), Compare(Links(), "f", "g"));

    [TestMethod]
    [DataRow("lf", "f", "File lf is a symbolic link while file f is a regular file\n")]
    [DataRow("empty", "dang", "File empty is a regular empty file while file dang is a symbolic link\n")]
    public void ALink_IsNeverTheSameAsWhatIsNoLink(string old, string @new, string expected) =>
        Assert.AreEqual((1, expected, string.Empty), Compare(Links(), old, @new));

    [TestMethod]
    public void WithoutTheOption_ALinkIsNotAskedAbout() =>
        Assert.AreEqual((0, string.Empty, string.Empty), new DiffRun().With("lf", "a\n").With("f", "a\n").Link("lf", "g").Run("lf", "f"));

    [TestMethod]
    [DataRow("diff: nothere: No such file or directory\n", "lf", "nothere")]
    [DataRow("diff: nothere: No such file or directory\n", "nothere", "lf")]
    [DataRow("diff: nothere: No such file or directory\n", "-N", "lf", "nothere")]
    [DataRow("diff: lf: Too many levels of symbolic links\n", "-N", "nothere", "lf")]
    [DataRow("diff: lf: Too many levels of symbolic links\n", "-P", "nothere", "lf")]
    public void ALinkBesideNothing_IsTrouble(string expected, params string[] arguments) =>
        Assert.AreEqual((2, string.Empty, expected), Compare(Links(), arguments));

    [TestMethod]
    public void StandardInput_IsNotComparedWithALink() =>
        Assert.AreEqual(
            (2, string.Empty, "snip diff: --no-dereference does not compare standard input with a symbolic link.\n"),
            Compare(Links(), "-", "lf"));

    [TestMethod]
    public void ALinkToADirectory_IsNoDirectory()
    {
        DiffRun run = new DiffRun().Folder("d").With("d/f", "a\n").With("f", "a\n").Link("ld", "d");

        Assert.AreEqual((2, string.Empty, "diff: d/ld: No such file or directory\n"), Compare(run, "ld", "d"));
        Assert.AreEqual((1, "File ld is a symbolic link while file f is a regular file\n", string.Empty), Compare(run, "ld", "f"));
    }

    [TestMethod]
    public void OnWindows_DevNullIsACharacterSpecialFile()
    {
        DiffRun run = new DiffRun { Windows = true }.Link("lf", "f");

        Assert.AreEqual(
            "File /dev/null is a character special file while file lf is a symbolic link\n",
            Compare(run, "/dev/null", "lf").Item2);
    }

    [TestMethod]
    public void WhatCannotBeLookedAt_IsComplainedOf()
    {
        DiffRun run = Links();
        run.Failures["shut"] = new UnauthorizedAccessException();

        Assert.AreEqual((2, string.Empty, "diff: shut: Permission denied\n"), Compare(run, "shut", "lf"));
    }

    [TestMethod]
    public void TargetsThatAreNotUtf8_AreNotCalledTheSame()
    {
        DiffRun run = new DiffRun().Link("a", "x\uFFFD").Link("b", "x\uFFFD");

        Assert.AreEqual(
            (2, string.Empty, "snip diff: a: a link target that is not UTF-8 is not compared.\n"),
            Compare(run, "a", "b"));
    }

    [TestMethod]
    public void InDirectories_LinksAreComparedByTheirWords_AndNeverEntered()
    {
        DiffRun run = new DiffRun().Folder("a", "b", "b/mix")
            .Link("a/up", "..").Link("b/up", "..")
            .Link("a/differ", "1").Link("b/differ", "2")
            .Link("a/mix", "x").With("b/mix/f", "1\n")
            .Link("a/only", "x");

        Assert.AreEqual(
            (1, "Symbolic links 'a/differ' -> '1' and 'b/differ' -> '2' differ\n"
                + "File a/mix is a symbolic link while file b/mix is a directory\nOnly in a: only\n"
                + "Files a/up and b/up are identical\n", string.Empty),
            Compare(run, "-r", "-s", "a", "b"));
    }

    [TestMethod]
    [DataRow(false, "Bad file descriptor")]
    [DataRow(true, "No such file or directory")]
    public void WithN_ALinkBesideNothingInADirectory_IsTrouble(bool windows, string inAbsentDirectory)
    {
        DiffRun run = new DiffRun { Windows = windows }.Folder("a", "b", "a/gone").Link("a/gone/l", "x").Link("a/only", "x").Link("b/new", "x");

        (int exitCode, string output, string error) = Compare(run, "-r", "-N", "a", "b");

        Assert.AreEqual((2, string.Empty), (exitCode, output));
        Assert.AreEqual(
            $"diff: b/gone/l: {inAbsentDirectory}\ndiff: a/new: No such file or directory\ndiff: b/only: No such file or directory\n",
            error);
    }

    [TestMethod]
    public void TheOtherWayRound_TheAbsentFirstDirectoryIsToldFromAPresentOne()
    {
        DiffRun run = new DiffRun().Folder("a", "b", "a/gone").Link("a/gone/l", "x").Link("a/only", "x");

        Assert.AreEqual(
            "diff: b/gone/l: Bad file descriptor\ndiff: b/only: No such file or directory\n",
            Compare(run, "-r", "-N", "b", "a").Item3);
    }

    [TestMethod]
    public void AnEntryThatOnlyLooksLikeALinkToTheFollowingFileSystem_IsKeptByListing()
    {
        DiffRun run = new DiffRun().Folder("a", "b");
        run.Entries["a/p"] = new DiffEntry(DiffEntryKind.Fifo, new FileIdentity(1, 2), 0);
        run.Link("b/p", "x");

        Assert.AreEqual("File a/p is a fifo while file b/p is a symbolic link\n", Compare(run, "a", "b").Item2);
    }

    [TestMethod]
    [DataRow("lf", "lf")]
    [DataRow("x", "x")]
    [DataRow("sub\\dir\\f", "sub/dir/f")]
    [DataRow(".\\f", "./f")]
    [DataRow("C:\\Windows\\x", "/cygdrive/c/Windows/x")]
    [DataRow("\\nowhere\\x", "/cygdrive/z/nowhere/x")]
    [DataRow("\\\\server\\share", "//server/share")]
    public void OnWindows_ATargetIsWrittenAsTheMsysBuildWritesIt(string held, string written) =>
        Assert.AreEqual(written, DiskDiffFileSystem.AsMsysWrites(held, "Z:\\work\\link"));
}
