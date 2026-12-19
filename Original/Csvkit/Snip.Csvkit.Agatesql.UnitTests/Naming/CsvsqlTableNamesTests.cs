namespace Snip.Csvkit.Agatesql.Naming;

/// <summary>Pins how csvsql 2.2.0 names each input's table (<c>csvkit/utilities/csvsql.py</c> lines 109-110, 179-188).</summary>
[TestClass]
public sealed class CsvsqlTableNamesTests
{
    /// <summary><c>--tables</c> names the inputs in order; once it runs out, a file takes its stem and standard input <c>stdin</c> (lines 181-188).</summary>
    [TestMethod]
    public void Next_TablesOption_NamesInOrderThenFallsBack()
    {
        CsvsqlTableNames names = new("foo,bar", windowsPaths: false);

        Assert.AreEqual("foo", names.Next("examples/dummy.csv"));
        Assert.AreEqual("bar", names.Next("-"));
        Assert.AreEqual("dummy2", names.Next("examples/dummy2.csv"));
        Assert.AreEqual("stdin", names.Next("-"));
    }

    /// <summary>An absent or empty <c>--tables</c> names nothing (line 109); <c>--tables ,</c> names two tables with empty names.</summary>
    [TestMethod]
    [DataRow(null, "dummy")]
    [DataRow("", "dummy")]
    [DataRow(",", "")]
    public void Next_EmptyOrAbsentTables_Falls(string? tables, string expected)
    {
        CsvsqlTableNames names = new(tables, windowsPaths: false);

        Assert.AreEqual(expected, names.Next("dummy.csv"));
    }

    /// <summary>Standard input is <c>-</c>, or an empty path, which csvkit also opens as <c>sys.stdin</c>.</summary>
    [TestMethod]
    [DataRow("-")]
    [DataRow("")]
    public void Next_StandardInput_IsStdin(string path)
    {
        Assert.AreEqual("stdin", new CsvsqlTableNames(null, windowsPaths: false).Next(path));
    }

    /// <summary>
    /// <c>os.path.splitext(os.path.basename(path))[0]</c> with <c>posixpath</c>: only the last extension goes, a
    /// leading-dot name keeps its dots, a backslash is part of the name.
    /// </summary>
    [TestMethod]
    [DataRow("dummy.csv", "dummy")]
    [DataRow("/data/2024.sales.csv", "2024.sales")]
    [DataRow("data.csv.gz", "data.csv")]
    [DataRow("noext", "noext")]
    [DataRow(".hidden", ".hidden")]
    [DataRow("..csv", "..csv")]
    [DataRow("..a.csv", "..a")]
    [DataRow("trailing.", "trailing")]
    [DataRow("dir.d/file", "file")]
    [DataRow("dir/", "")]
    [DataRow("C:\\data\\x.csv", "C:\\data\\x")]
    public void Next_PosixPath_TakesTheStem(string path, string expected)
    {
        Assert.AreEqual(expected, new CsvsqlTableNames(null, windowsPaths: false).Next(path));
    }

    /// <summary>With <c>ntpath</c> a backslash separates too, and a drive's <c>X:</c> is not part of the name.</summary>
    [TestMethod]
    [DataRow("C:\\data\\x.csv", "x")]
    [DataRow("C:x.csv", "x")]
    [DataRow("dir/sub\\y.tsv", "y")]
    [DataRow("z.csv", "z")]
    [DataRow("a", "a")]
    public void Next_WindowsPath_TakesTheStem(string path, string expected)
    {
        Assert.AreEqual(expected, new CsvsqlTableNames(null, windowsPaths: true).Next(path));
    }

    /// <summary>The platform's own path rules apply through <see cref="CsvsqlTableNames.ForThisPlatform"/>.</summary>
    [TestMethod]
    public void ForThisPlatform_Path_ReadsItAsThisPlatformDoes()
    {
        string expected = OperatingSystem.IsWindows() ? "x" : "d\\x";

        Assert.AreEqual(expected, CsvsqlTableNames.ForThisPlatform(null).Next("d\\x.csv"));
    }

    /// <summary>A null path is refused.</summary>
    [TestMethod]
    public void Next_NullPath_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvsqlTableNames(null, windowsPaths: false).Next(null!));
    }
}
