using Snip.UserSettings;

namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerRcLoaderTests
{
    private static MillerCommandLine Parse(FakeMillerSeams seams, params string[] arguments)
        => MillerCommandLineParser.Parse(arguments, seams.Seams);

    [TestMethod]
    public void Load_MlrrcVariable_ReadsOnlyThatFile()
    {
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc";
        seams.Environment["HOME"] = "/home/u";
        seams.Files["rc"] = "ojson\n# comment\n  \n--ifs ;  # trailing\nicsv";
        seams.Files["/home/u/.mlrrc"] = "oxtab\n";

        MillerCommandLine commandLine = Parse(seams, "cat");

        Assert.AreEqual("json", commandLine.Options.Writer.OutputFileFormat);
        Assert.AreEqual(";", commandLine.Options.Reader.Ifs);
        Assert.AreEqual("dkvp", commandLine.Options.Reader.InputFileFormat);
        CollectionAssert.DoesNotContain(seams.FilesRead, "/home/u/.mlrrc");
    }

    [TestMethod]
    public void Load_UnreadableMlrrc_FallsBackToHomeXdgAndCurrentDirectory()
    {
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "missing";
        seams.Environment["HOME"] = "/home/u";
        seams.Files["/home/u/.mlrrc"] = "icsv\n";
        seams.Files["/home/u/.config/miller/mlrrc"] = "ojson\n";
        seams.Files["./.mlrrc"] = "ofs tab\n";

        MillerCommandLine commandLine = Parse(seams, "cat");

        Assert.AreEqual("csv", commandLine.Options.Reader.InputFileFormat);
        Assert.AreEqual("json", commandLine.Options.Writer.OutputFileFormat);
        Assert.AreEqual("\\t", commandLine.Options.Writer.Ofs);
    }

    /// <summary>Measured: mlr passes over a file it cannot open, but stops at one it cannot read, such as a folder.</summary>
    [TestMethod]
    public void Load_MlrrcThatOpensButCannotBeRead_StopsTheRun()
    {
        MillerOptionSeams seams = new FakeMillerSeams().Seams with { ReadFile = path => MillerFileRead.Failure($"read {path}: is a directory") };

        MillerCommandLine commandLine = MillerCommandLineParser.Parse(["cat"], seams);

        Assert.AreEqual("mlr: read ./.mlrrc: is a directory", commandLine.ErrorMessage);
    }

    [TestMethod]
    public void Load_XdgConfigHome_IsUsedWhenSet()
    {
        FakeMillerSeams seams = new();
        seams.Environment["XDG_CONFIG_HOME"] = "/cfg";
        seams.Files["/cfg/miller/mlrrc"] = "ojson\n";

        MillerCommandLine commandLine = Parse(seams, "cat");

        Assert.AreEqual("json", commandLine.Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void Load_CommandLineFlags_OverrideMlrrc()
    {
        FakeMillerSeams seams = new();
        seams.Files["./.mlrrc"] = "ojson\n";

        MillerCommandLine commandLine = Parse(seams, "--oxtab", "cat");

        Assert.AreEqual("xtab", commandLine.Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void Load_NoneOrNorc_ReadsNothing()
    {
        FakeMillerSeams none = new();
        none.Environment["MLRRC"] = "__none__";
        none.Files["./.mlrrc"] = "ojson\n";
        FakeMillerSeams norc = new();
        norc.Files["./.mlrrc"] = "ojson\n";

        Assert.AreEqual("dkvp", Parse(none, "cat").Options.Writer.OutputFileFormat);
        Assert.AreEqual("dkvp", Parse(norc, "--norc", "cat").Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void Load_Profile_ReadsItsSectionOnly()
    {
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc";
        seams.Files["rc"] = "--ofs ;\n[p1]\nojson\n[ p2 ]\noxtab\n";

        MillerCommandLine p1 = Parse(seams, "--profile", "p1", "cat");
        MillerCommandLine p2 = Parse(seams, "-P", "p2", "cat");
        MillerCommandLine none = Parse(seams, "cat");

        Assert.AreEqual("json", p1.Options.Writer.OutputFileFormat);
        Assert.AreEqual(";", p1.Options.Writer.Ofs);
        Assert.AreEqual("xtab", p2.Options.Writer.OutputFileFormat);
        Assert.AreEqual("dkvp", none.Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void Load_ProfileErrors_GiveUpstreamMessages()
    {
        FakeMillerSeams withRc = new();
        withRc.Environment["MLRRC"] = "rc4";
        withRc.Files["rc4"] = "ojson\n";
        FakeMillerSeams none = new();
        none.Environment["MLRRC"] = "__none__";
        FakeMillerSeams home = new();
        home.Environment["HOME"] = "/h";
        home.Files["/h/.mlrrc"] = "ojson\n";
        home.Files["./.mlrrc"] = "icsv\n";

        Assert.AreEqual("mlr: --profile \"p2\" was specified, but no [p2] section was found in rc4", Parse(withRc, "--profile", "p2", "cat").ErrorMessage);
        Assert.AreEqual("mlr: --profile \"x\" was specified, but .mlrrc processing is disabled since the MLRRC environment variable is set to \"__none__\"", Parse(none, "--profile", "x", "cat").ErrorMessage);
        Assert.AreEqual("mlr: --profile \"x\" was specified along with --norc, which disables .mlrrc processing.", Parse(new FakeMillerSeams(), "--norc", "--profile", "x", "cat").ErrorMessage);
        Assert.AreEqual("mlr: --profile \"x\" was specified, but no .mlrrc file was found", Parse(new FakeMillerSeams(), "--profile", "x", "cat").ErrorMessage);
        Assert.AreEqual("mlr: --profile \"x\" was specified, but no [x] section was found in /h/.mlrrc, ./.mlrrc", Parse(home, "--profile", "x", "cat").ErrorMessage);
    }

    [TestMethod]
    [DataRow("nosuch\n", "mlr: parse error at file \"rc\" line 1: nosuch")]
    [DataRow("# c\n[bad\n", "mlr: parse error at file \"rc\" line 2: [bad")]
    [DataRow("[]\n", "mlr: parse error at file \"rc\" line 1: []")]
    [DataRow("[a]b]\n", "mlr: parse error at file \"rc\" line 1: [a]b]")]
    [DataRow("prepipe cat\n", "mlr: parse error at file \"rc\" line 1: prepipe cat")]
    [DataRow("ifs\n", "mlr: option \"--ifs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.")]
    public void Load_BadLine_GivesUpstreamError(string contents, string expected)
    {
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc";
        seams.Files["rc"] = contents;

        Assert.AreEqual(expected, Parse(seams, "cat").ErrorMessage);
    }

    [TestMethod]
    public void Load_BadLineInDefaultPath_GivesUpstreamError()
    {
        FakeMillerSeams seams = new();
        seams.Files["./.mlrrc"] = "nosuch\n";

        Assert.AreEqual("mlr: parse error at file \"./.mlrrc\" line 1: nosuch", Parse(seams, "cat").ErrorMessage);
    }

    // Each case below was measured from the pinned mlr 6.24.0 on 2026-12-18 (BL-235).

    [TestMethod]
    public void Load_InformationFlagInMlrrc_StopsTheRunAsOnTheCommandLine()
    {
        // MLRRC=rc8 (list-color-names, ojson) mlr --icsv head -n 1 in.csv prints the colour names and exits 0.
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc8";
        seams.Files["rc8"] = "list-color-names\nojson\n";

        MillerCommandLine commandLine = Parse(seams, "--icsv", "head", "-n", "1", "in.csv");

        Assert.AreEqual(MillerCommandLineOutcome.Information, commandLine.Outcome);
        Assert.AreEqual("--list-color-names", commandLine.Request);
        Assert.AreEqual(0, commandLine.ExitCode);
    }

    [TestMethod]
    public void Load_HomeThenCurrentDirectory_TheLaterFileWins()
    {
        // HOME/.mlrrc = ojson, ./.mlrrc = ojsonl gives JSON Lines; MLRRC=missing falls back to both.
        FakeMillerSeams seams = new();
        seams.Environment["HOME"] = "/h";
        seams.Files["/h/.mlrrc"] = "ojson\n";
        seams.Files["./.mlrrc"] = "ojsonl\n";
        FakeMillerSeams missing = new();
        missing.Environment["HOME"] = "/h";
        missing.Environment["MLRRC"] = "missing";
        missing.Files["/h/.mlrrc"] = "ojson\n";
        missing.Files["./.mlrrc"] = "ojsonl\n";

        Assert.AreEqual("jsonl", Parse(seams, "--icsv", "cat", "in.csv").Options.Writer.OutputFileFormat);
        Assert.AreEqual("jsonl", Parse(missing, "--icsv", "cat", "in.csv").Options.Writer.OutputFileFormat);
        CollectionAssert.AreEqual(new[] { "/h/.mlrrc", "/h/.config/miller/mlrrc", "./.mlrrc" }, seams.FilesRead);
    }

    [TestMethod]
    public void Load_HomeOnly_IsRead()
    {
        // ./.mlrrc removed: HOME/.mlrrc alone (ojson) gives JSON.
        FakeMillerSeams seams = new();
        seams.Environment["HOME"] = "/h";
        seams.Files["/h/.mlrrc"] = "ojson\n";

        Assert.AreEqual("json", Parse(seams, "--icsv", "cat", "in.csv").Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void Load_EmptyHome_ReadsOnlyTheCurrentDirectory()
    {
        // HOME= mlr --icsv cat in.csv reads no $HOME/.mlrrc.
        FakeMillerSeams seams = new();
        seams.Environment["HOME"] = "";

        Parse(seams, "--icsv", "cat", "in.csv");

        CollectionAssert.AreEqual(new[] { "./.mlrrc" }, seams.FilesRead);
    }

    [TestMethod]
    public void Load_MlrrcVariable_ReplacesHomeAndCurrentDirectory()
    {
        // MLRRC=mine (oxtab) with HOME/.mlrrc and ./.mlrrc present gives XTAB.
        FakeMillerSeams seams = new();
        seams.Environment["HOME"] = "/h";
        seams.Environment["MLRRC"] = "mine";
        seams.Files["mine"] = "oxtab\n";
        seams.Files["/h/.mlrrc"] = "ojson\n";
        seams.Files["./.mlrrc"] = "ojsonl\n";

        Assert.AreEqual("xtab", Parse(seams, "--icsv", "cat", "in.csv").Options.Writer.OutputFileFormat);
        CollectionAssert.AreEqual(new[] { "mine" }, seams.FilesRead);
    }

    [TestMethod]
    public void Load_LastLineWithoutNewline_IsIgnored()
    {
        // MLRRC=rc4 holding "ojson" with no newline: mlr --icsv head -n 1 in.csv still writes DKVP.
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc4";
        seams.Files["rc4"] = "ojson";

        Assert.AreEqual("dkvp", Parse(seams, "--icsv", "head", "-n", "1", "in.csv").Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void Load_NorcLine_IsAFlagLikeAnyOther()
    {
        // MLRRC=rc5 (norc, ojson) still gives JSON.
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc5";
        seams.Files["rc5"] = "norc\nojson\n";

        Assert.AreEqual("json", Parse(seams, "--icsv", "cat", "in.csv").Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    [DataRow("ojson\r\nbad thing\r\n", "mlr: parse error at file \"rc\" line 2: bad thing\r")]
    [DataRow("ifs=;\n", "mlr: parse error at file \"rc\" line 1: ifs=;")]
    [DataRow("version\n", "mlr: parse error at file \"rc\" line 1: version")]
    [DataRow("load f.mlr\n", "mlr: parse error at file \"rc\" line 1: load f.mlr")]
    [DataRow("-P x\n", "mlr: parse error at file \"rc\" line 1: -P x")]
    public void Load_MeasuredBadLines_GiveUpstreamErrors(string contents, string expected)
    {
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc";
        seams.Files["rc"] = contents;

        MillerCommandLine commandLine = Parse(seams, "--icsv", "head", "-n", "1", "in.csv");

        Assert.AreEqual(expected, commandLine.ErrorMessage);
        Assert.AreEqual(1, commandLine.ExitCode);
    }

    [TestMethod]
    public void Load_ProfileInHomeAndCurrentDirectory_NamesBothInItsError()
    {
        // HOME/.mlrrc and ./.mlrrc with no [zz]: the error lists $HOME/.mlrrc (HOME joined with "/.mlrrc" as given), then ./.mlrrc.
        FakeMillerSeams seams = new();
        seams.Environment["HOME"] = "C:\\Users\\u";
        seams.Files["C:\\Users\\u/.mlrrc"] = "ojson\n";
        seams.Files["./.mlrrc"] = "ojsonl\n";

        Assert.AreEqual(
            "mlr: --profile \"zz\" was specified, but no [zz] section was found in C:\\Users\\u/.mlrrc, ./.mlrrc",
            Parse(seams, "--icsv", "--profile", "zz", "cat", "in.csv").ErrorMessage);
    }

    [TestMethod]
    [DataRow("ojson\n")]
    [DataRow("no such flag\n")]
    [DataRow("list-color-names\n")]
    public void Load_UserSettingsAreIgnored_ReadsNoFile(string text)
    {
        FakeMillerSeams seams = new();
        seams.Environment["MLRRC"] = "rc";
        seams.Environment["HOME"] = "/home/u";
        foreach (string path in new[] { "rc", "/home/u/.mlrrc", "/home/u/.config/miller/mlrrc", "./.mlrrc" })
        {
            seams.Files[path] = text;
        }

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        MillerCommandLine commandLine = Parse(seams, "cat");

        Assert.AreEqual(MillerCommandLineOutcome.Run, commandLine.Outcome);
        Assert.AreEqual("dkvp", commandLine.Options.Writer.OutputFileFormat);
        Assert.IsEmpty(seams.FilesRead);
    }

    [TestMethod]
    public void Load_ProfileWhileUserSettingsAreIgnored_SaysThatNoFileIsRead()
    {
        FakeMillerSeams seams = new();
        seams.Files["./.mlrrc"] = "[p]\nojson\n";

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();

        Assert.AreEqual("mlr: --profile \"p\" was specified, but .mlrrc files are not read here", Parse(seams, "--profile", "p", "cat").ErrorMessage);
    }
}
