namespace Snip.Eza;

/// <summary>Pins the width <c>snip list</c> fits a grid to when standard output is not a terminal, as measured on eza 0.23.5.</summary>
[TestClass]
public sealed class EzaGridWithoutTerminalTests
{
    private const string Grid = "a.txt  big.bin  empty  src\n";
    private const string Lines = "a.txt\nbig.bin\nempty\nsrc\n";

    [TestMethod]
    [DataRow(Grid, "-G")]
    [DataRow(Grid, "-G", "-x")]
    [DataRow(Grid, "-G", "-w", "0")]
    [DataRow(Lines)]
    [DataRow(Lines, "-x")]
    [DataRow(Lines, "-w", "0")]
    [DataRow(Lines, "-G", "-1")]
    [DataRow(Lines, "-G", "-w", "5")]
    public void Run_OutputIsNoTerminal_PrintsAGridOnlyWhenAskedForOne(string expected, params string[] options)
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, _) = fixture.Run([.. options, fixture.Root]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("-G", "f10  f14  f18  f22  f26  f30  f34  f38  f42  f46  f50  f54  f58\n")]
    [DataRow("-Gx", "f10  f11  f12  f13  f14  f15  f16  f17  f18  f19  f20  f21  f22  f23  f24  f25\n")]
    public void Run_GridOfNoKnownWidth_FitsEightyColumns(string option, string firstLine)
    {
        using EzaFixture fixture = new();
        string directory = fixture.PathOf("many");
        Directory.CreateDirectory(directory);
        for (int number = 10; number <= 60; number++)
        {
            File.WriteAllText(Path.Join(directory, $"f{number}"), string.Empty);
        }

        Assert.StartsWith(firstLine, fixture.Run(option, directory).Output);
    }

    [TestMethod]
    public void Run_GridOfNoKnownWidthWithRecursion_FitsEachDirectoryIntoAGrid()
    {
        using EzaFixture fixture = new();

        Assert.Contains("src:\n", fixture.Run("-GR", "--no-quotes", fixture.Root).Output);
        Assert.Contains("\nmain.rs  sub\n", fixture.Run("-GR", "--no-quotes", fixture.Root).Output);
    }

    [TestMethod]
    [DataRow("80", Lines)]
    [DataRow("x", Lines)]
    public void Run_WidthZero_LeavesColumnsUnread(string columns, string expected)
    {
        using EzaFixture fixture = new();
        fixture.Environment["COLUMNS"] = columns;

        (int exitCode, string output, _) = fixture.Run("-w", "0", fixture.Root);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Run_WidthZeroAtATerminal_FitsTheTerminal()
    {
        using EzaFixture fixture = new() { OutputIsTerminal = true, TerminalWidth = 16 };

        (_, string output, _) = fixture.Run("--color=never", "-w", "0", fixture.Root);

        Assert.AreEqual("a.txt    empty\nbig.bin  src\n", output);
    }
}
