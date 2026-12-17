namespace Snip.Duff;

// Expected texts are duff 0.5.2 src/duff.c (usage, bugs, version, main) and glibc getopt's diagnostics.
[TestClass]
public sealed class DuffOptionParserTests
{
    [TestMethod]
    public void Help_PrintsUsageAndBugReportLine_ExitsZero()
    {
        DuffRun run = DuffRun.Of("-h");

        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual(DuffMessages.Usage, run.Output);
        StringAssert.StartsWith(run.Output, "Usage: duff [-0HLPaepqrtz] [-d function] [-f format] [-l size] [file ...]\n");
        StringAssert.EndsWith(run.Output, "  -z  do not report empty files\nReport bugs to <elmindreda@elmindreda.org>\n");
        Assert.AreEqual(string.Empty, run.Error);
    }

    [TestMethod]
    public void Version_PrintsVersionLines_ExitsZero()
    {
        DuffRun run = DuffRun.Of("-v");

        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual("duff 0.5.2\nCopyright (c) 2005 Camilla Berglund <elmindreda@elmindreda.org>\nduff contains shaX-asaddi\nCopyright (c) 2001-2003 Allan Saddi <allan@saddi.com>\n", run.Output);
    }

    [TestMethod]
    public void BundledLetters_ActInOrder_HelpAfterVersionNeverRuns()
    {
        DuffRun run = DuffRun.Of("-0HLPaeprtzqv", "-h");

        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual(DuffMessages.Version, run.Output);
    }

    [TestMethod]
    public void UnknownOption_PrintsGetoptDiagnosticAndUsage_ExitsOne()
    {
        DuffRun run = DuffRun.Of("-rx");

        Assert.AreEqual(1, run.ExitCode);
        Assert.AreEqual("duff: invalid option -- 'x'\n", run.Error);
        Assert.AreEqual(DuffMessages.Usage, run.Output);
    }

    [TestMethod]
    public void LongOptionSpelling_IsReadAsLetters_FirstDashIsInvalid()
    {
        DuffRun run = DuffRun.Of("--help");

        Assert.AreEqual(1, run.ExitCode);
        Assert.AreEqual("duff: invalid option -- '-'\n", run.Error);
    }

    [TestMethod]
    [DataRow("-d")]
    [DataRow("-rf")]
    [DataRow("-l")]
    public void MissingArgument_PrintsGetoptDiagnosticAndUsage_ExitsOne(string option)
    {
        DuffRun run = DuffRun.Of(option);

        Assert.AreEqual(1, run.ExitCode);
        Assert.AreEqual($"duff: option requires an argument -- '{option[^1]}'\n", run.Error);
        Assert.AreEqual(DuffMessages.Usage, run.Output);
    }

    [TestMethod]
    public void UnsupportedDigest_PrintsError_ExitsOneBeforeLaterOptions()
    {
        DuffRun run = DuffRun.Of("-d", "md5", "-v");

        Assert.AreEqual(1, run.ExitCode);
        Assert.AreEqual("duff: md5 is not a supported digest function\n", run.Error);
        Assert.AreEqual(string.Empty, run.Output);
    }

    [TestMethod]
    [DataRow("-dSHA256")]
    [DataRow("-dsha1")]
    [DataRow("-dSha384")]
    [DataRow("-dsha512")]
    public void SupportedDigest_AttachedAnyCase_IsAccepted(string option)
    {
        DuffRun run = DuffRun.Of(option, "-v");

        Assert.AreEqual(0, run.ExitCode);
    }

    [TestMethod]
    public void ThoroughWithDigestHeader_PrintsError_ExitsOne()
    {
        DuffRun run = DuffRun.Of("-t", "-f", "%n %d");

        Assert.AreEqual(1, run.ExitCode);
        Assert.AreEqual("duff: Digest (%d) is not calculated in thorough mode (-t)\n", run.Error);
    }

    [TestMethod]
    public void InvalidSampleLimit_WarnsEvenWhenQuiet_AndCarriesOn()
    {
        DuffRun run = DuffRun.Of("-q", "-l", "lots", "missing");

        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual("duff: Ignoring invalid sample limit lots\n", run.Error);
    }

    [TestMethod]
    public void OperandsAnywhere_ArePermutedAndOptionsAfterThemStillAct()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "x").AddFile("b", "x");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "a", "-f", "%n", "b", "-", "-e");

        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual("b\n", run.Output);
        Assert.AreEqual("duff: -: No such file or directory\n", run.Error);
    }

    [TestMethod]
    public void DoubleDash_EndsOptions()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("-v", "x").AddFile("b", "x");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "-f", "", "--", "-v", "b");

        Assert.AreEqual("-v\nb\n", run.Output);
    }
}
