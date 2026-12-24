namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerSeamRecordTests
{
    [TestMethod]
    public void Factories_MakeTheirOutcomes()
    {
        Assert.AreEqual("x", MillerFileRead.Success("x").Contents);
        Assert.AreEqual("why", MillerFileRead.Failure("why").ErrorText);
        Assert.IsTrue(MillerFileRead.Success("text").WasOpened);
        Assert.IsTrue(MillerFileRead.Failure("read x: is a directory").WasOpened);
        Assert.IsFalse(MillerFileRead.Failure("open x: permission denied").WasOpened);
        Assert.AreEqual(MillerVerbScanOutcome.Consumed, MillerVerbScan.Consumed(3).Outcome);
        Assert.IsFalse(MillerVerbScan.Consumed(3).IgnoresInput);
        Assert.AreEqual(MillerVerbScanOutcome.NotFound, MillerVerbScan.NotFound().Outcome);
        Assert.AreEqual(1, MillerVerbScan.Failed("m").ExitCode);
        Assert.AreEqual(2, MillerVerbScan.Exited(2).ExitCode);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerCommandLineParser.Parse(null!, new FakeMillerSeams().Seams));
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerCommandLineParser.Parse([], null!));
    }

    [TestMethod]
    public void Expand_EmptyArgumentFile_GivesOnlyTheRest()
    {
        FakeMillerSeams seams = new();
        seams.Files["empty"] = "";
        seams.Files["noStrip"] = "--ojson # kept\n";

        (IReadOnlyList<string> arguments, string? error) = MillerArgumentFile.Expand(["-s", "empty", "cat"], seams.ReadFile);
        (IReadOnlyList<string> kept, _) = MillerArgumentFile.Expand(["--s-no-comment-strip", "noStrip"], seams.ReadFile);

        Assert.IsNull(error);
        Assert.AreEqual("--|cat", string.Join('|', arguments));
        Assert.AreEqual("--ojson|#|kept|--", string.Join('|', kept));
    }
}
