namespace Snip.Fd.Output;

/// <summary>Pins the colours fd 10.5.2 chose for each file, measured on 2026-12-16.</summary>
[TestClass]
public sealed class FdColourTableTests
{
    [TestMethod]
    public void FdDefault_MeasuredFiles_TakeFdsOwnColours()
    {
        FdColourTable table = FdColourTable.FromLsColors(null);

        Assert.AreSame(FdColourTable.FdDefault, table);
        Assert.AreEqual("38;5;81", table.DirectoryStyle);
        Assert.AreEqual("38;5;48", table.StyleForFile("main.rs", isExecutable: false));
        Assert.AreEqual("38;5;48", table.StyleForFile("A.RS", isExecutable: false));
        Assert.AreEqual("38;5;149", table.StyleForFile("data.json", isExecutable: false));
        Assert.AreEqual("4;38;5;203", table.StyleForFile("a.tar.gz", isExecutable: false));
        Assert.AreEqual("1;38;5;203", table.StyleForFile("run.exe", isExecutable: false));
        Assert.AreEqual("1", table.StyleForFile("my.TODO", isExecutable: false));
        Assert.AreEqual("38;5;243", table.StyleForFile("note~", isExecutable: false));
        Assert.IsNull(table.StyleForFile("noext", isExecutable: false));
        Assert.IsNull(table.StyleForFile("x.xml", isExecutable: false));
        Assert.IsNull(table.StyleForFile("x.CFUserTextEncoding", isExecutable: false));
    }

    [TestMethod]
    public void FdDefault_Executable_TakesEx()
    {
        Assert.AreEqual("1;38;5;203", FdColourTable.FdDefault.StyleForFile("script.sh", isExecutable: true));
    }

    [TestMethod]
    public void Parse_EmptyValue_KeepsBuiltInDirectoryAndExecutableColours()
    {
        FdColourTable table = FdColourTable.FromLsColors(string.Empty);

        Assert.AreEqual("1;34", table.DirectoryStyle);
        Assert.AreEqual("1;32", table.ExecutableStyle);
        Assert.IsNull(table.FileStyle);
        Assert.IsNull(table.StyleForFile("main.rs", isExecutable: false));
        Assert.AreEqual("1;32", table.StyleForFile("main.rs", isExecutable: true));
    }

    [TestMethod]
    public void Parse_GivenIndicators_OverrideBuiltIns()
    {
        FdColourTable table = FdColourTable.Parse("di=:fi=35:ex=:no=31:junk:*.rs=33");

        Assert.IsNull(table.DirectoryStyle);
        Assert.AreEqual("35", table.FileStyle);
        Assert.AreEqual("35", table.StyleForFile("noext", isExecutable: true));
        Assert.AreEqual("33", table.StyleForFile("main.rs", isExecutable: true));
    }

    [TestMethod]
    public void StyleForFile_SeveralSuffixesMatch_LastEntryWins()
    {
        Assert.AreEqual("31", FdColourTable.Parse("*.gz=36:*.tar.gz=31").StyleForFile("b.TAR.GZ", isExecutable: false));
        Assert.AreEqual("36", FdColourTable.Parse("*.tar.gz=31:*.gz=36").StyleForFile("a.tar.gz", isExecutable: false));
    }

    [TestMethod]
    public void StyleForFile_InvalidSuffixStyle_PrintsPlain()
    {
        FdColourTable table = FdColourTable.Parse("fi=35:*.rs=32\n");

        Assert.IsNull(table.StyleForFile("x.rs", isExecutable: false));
    }

    [TestMethod]
    public void StyleForFile_SuffixesDifferingOnlyByCase_CompareCaseSensitively()
    {
        Assert.AreEqual("32", FdColourTable.Parse("*.TODO=32:*.todo=33").StyleForFile("my.TODO", isExecutable: false));
        Assert.AreEqual("34", FdColourTable.Parse("*.zz=32:*.ZZ=33:*.zz=34").StyleForFile("f.zz", isExecutable: false));
        Assert.AreEqual("31", FdColourTable.Parse("*.RS=31").StyleForFile("x.rs", isExecutable: false));
        Assert.AreEqual("31", FdColourTable.Parse("*.rs=31").StyleForFile(".rs", isExecutable: false));
    }

    [TestMethod]
    public void Arguments_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdColourTable.Parse(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FdColourTable.FdDefault.StyleForFile(null!, isExecutable: false));
    }
}
