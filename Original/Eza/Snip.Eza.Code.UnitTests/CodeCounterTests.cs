using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;

namespace Snip.Eza.Code;

/// <summary>
/// Pins <see cref="CodeCounter"/> to the bytes eza 0.23.5 printed for the same files with <c>--code</c> and <c>--loc</c>.
/// </summary>
[TestClass]
public sealed class CodeCounterTests
{
    private const string E = "\u001b";

    [TestMethod]
    public void Table_Both_ShowsCountsSharesAndBars()
    {
        using CodeFixture fixture = Mixed();

        Assert.AreEqual(
            " Language  Files  Lines  Code  Comments  Blanks  Code %\n"
            + " Rust          1      8     3         4       1   37.5%  ████████████████\n"
            + " Markdown      1      3     2         0       1   25.0%  ██████████▋\n"
            + " Python        1      6     2         4       0   25.0%  ██████████▋\n"
            + " JSON          1      1     1         0       0   12.5%  █████▍\n"
            + new string('─', 73) + "\n"
            + " Total         4     18     8         8       2  100.0%\n",
            Counter(fixture).Table([fixture.Root], CodeMode.Both));
    }

    [TestMethod]
    public void TotalCode_Cancelled_ThrowsBeforeTheFirstEntry()
    {
        using CodeFixture fixture = Mixed();
        CodeCounter counter = new(fixture, fixture.ReadEnvironmentVariable, null, false, new CancellationToken(canceled: true));

        Assert.ThrowsExactly<OperationCanceledException>(() => counter.TotalCode([fixture.Root]));
        Assert.ThrowsExactly<OperationCanceledException>(() => counter.Table([fixture.Root], CodeMode.Both));
    }

    [TestMethod]
    public void Table_Lines_ShowsTheCounts()
    {
        using CodeFixture fixture = new CodeFixture().File("a.py");

        Assert.AreEqual(
            " Language  Files  Lines  Code  Comments  Blanks\n"
            + " Python        2      2     2         0       0\n"
            + new string('─', 47) + "\n"
            + " Total         2      2     2         0       0\n",
            Counter(fixture).Table([fixture.PathOf("a.py"), fixture.Root], CodeMode.Lines));
    }

    [TestMethod]
    public void Table_Percent_ShowsFilesAndShares()
    {
        using CodeFixture fixture = Mixed();

        Assert.AreEqual(
            " Language  Files  Code %\n"
            + " Rust          1   37.5%  ████████████████\n"
            + " Markdown      1   25.0%  ██████████▋\n"
            + " Python        1   25.0%  ██████████▋\n"
            + " JSON          1   12.5%  █████▍\n"
            + new string('─', 42) + "\n"
            + " Total         4  100.0%\n",
            Counter(fixture).Table([fixture.Root], CodeMode.Percent));
    }

    [TestMethod]
    public void Table_OnlyComments_HasNoShares()
    {
        using CodeFixture fixture = new CodeFixture().File("a.py", "# c\n");

        Assert.AreEqual(
            " Language  Files  Lines  Code  Comments  Blanks  Code %\n"
            + " Python        1      1     0         1       0       -\n"
            + new string('─', 57) + "\n"
            + " Total         1      1     0         1       0       -\n",
            Counter(fixture).Table([fixture.Root], CodeMode.Both));
    }

    [TestMethod]
    [DataRow(true, "  1,234  1,234", 74)]
    [DataRow(false, "   1234  1234", 73)]
    public void Table_Thousands_AreGroupedOnWindowsOnly(bool windows, string counts, int ruleWidth)
    {
        using CodeFixture fixture = new CodeFixture().File("a.py", string.Concat(Enumerable.Repeat("x\n", 1234)));

        string table = new CodeCounter(fixture, fixture.ReadEnvironmentVariable, null, windows).Table([fixture.Root], CodeMode.Both);

        StringAssert.Contains(table, " Python        1" + counts + "         0       0  100.0%  ████████████████\n");
        StringAssert.Contains(table, "\n" + new string('─', ruleWidth) + "\n");
    }

    [TestMethod]
    public void Table_Coloured_PaintsEachColumnInItsKey()
    {
        using CodeFixture fixture = new CodeFixture().File("a.py");

        Assert.AreEqual(
            $" {E}[4mLanguage{E}[0m  {E}[4mFiles{E}[0m  {E}[4mLines{E}[0m  {E}[4mCode{E}[0m  {E}[4mComments{E}[0m  {E}[4mBlanks{E}[0m  {E}[4mCode %{E}[0m\n"
            + $" {E}[34mPython{E}[0m        {E}[32m1{E}[0m      {E}[1;90m1{E}[0m     {E}[32m1{E}[0m         {E}[1;90m0{E}[0m       {E}[1;90m0{E}[0m  {E}[32m100.0%{E}[0m  {E}[1;34m████████████████{E}[0m\n"
            + $"{E}[1;90m{new string('─', 73)}{E}[0m\n"
            + $" {E}[1mTotal{E}[0m         {E}[1m1{E}[0m      {E}[1m1{E}[0m     {E}[1m1{E}[0m         {E}[1m0{E}[0m       {E}[1m0{E}[0m  {E}[1m100.0%{E}[0m\n",
            Counter(fixture, EzaTheme.CreateDefault()).Table([fixture.Root], CodeMode.Both));
    }

    [TestMethod]
    public void Table_NothingToCount_SaysSo()
    {
        using CodeFixture fixture = new CodeFixture().File("n.txt");

        Assert.AreEqual("Nothing to count: no file --code could read is in a language it knows. In a directory it skips names that start with . and what git ignores.\n", Counter(fixture).Table([fixture.Root], CodeMode.Both));
        Assert.AreEqual($"{E}[1;90mNothing to count: no file --code could read is in a language it knows. In a directory it skips names that start with . and what git ignores.{E}[0m\n", Counter(fixture, EzaTheme.CreateDefault()).Table([fixture.Root], CodeMode.Lines));
    }

    [TestMethod]
    public void TotalCode_SeveralPaths_AddsThemUpRepeatsIncluded()
    {
        using CodeFixture fixture = Mixed();

        Assert.AreEqual(8, Counter(fixture).TotalCode([fixture.Root]));
        Assert.AreEqual(4, Counter(fixture).TotalCode([fixture.PathOf("a.py"), fixture.PathOf("a.py")]));
    }

    [TestMethod]
    public void Cells_CountedFile_ShowsLanguageCodeAndShare()
    {
        using CodeFixture fixture = Mixed();

        Assert.AreEqual(new CodeCells(new("Python", 6), new("2", 1), new("25.0%", 5)), Counter(fixture).Cells(fixture.PathOf("a.py"), 8));
        Assert.AreEqual(
            new CodeCells(new($"{E}[34mPython{E}[0m", 6), new($"{E}[32m2{E}[0m", 1), new($"{E}[1;90m-{E}[0m", 1)),
            Counter(fixture, EzaTheme.CreateDefault()).Cells(fixture.PathOf("a.py"), 0));
    }

    [TestMethod]
    public void Cells_EntryNotCounted_ShowsDashesBesideTheLanguageItsNameHas()
    {
        using CodeFixture fixture = new CodeFixture().File("dir.py/n.txt");
        GridCell dash = new("-", 1);

        Assert.AreEqual(new CodeCells(new("Python", 6), dash, dash), Counter(fixture).Cells(fixture.PathOf("dir.py"), 8));
        Assert.AreEqual(new CodeCells(dash, dash, dash), Counter(fixture).Cells(fixture.PathOf("dir.py/n.txt"), 8));
    }

    private static CodeCounter Counter(CodeFixture fixture, EzaTheme? theme = null) => new(fixture, fixture.ReadEnvironmentVariable, theme, windows: false);

    private static CodeFixture Mixed() => new CodeFixture()
        .File("src/main.rs", "// c\nfn main() {\n\n  let a = \"//x\"; // t\n  /* b\n\n  */\n}\n")
        .File("a.py", "# c\nimport os\n\"\"\"\ndoc\n\"\"\"\nx=1\n")
        .File("a.txt", "hello\n")
        .File("R.md", "# T\n\ntext\n")
        .File("j.json", "{\"a\":1}\n");
}
