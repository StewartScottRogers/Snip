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

    [TestMethod]
    public void Load_InformationFlagInMlrrc_IsTakenAsHandled()
    {
        FakeMillerSeams seams = new();
        seams.Files["./.mlrrc"] = "list-color-names\nojson\n";

        Assert.AreEqual("json", Parse(seams, "cat").Options.Writer.OutputFileFormat);
    }
}
