namespace Snip.Eza;

/// <summary>Pins what <c>EZA_GRID_ROWS</c> does to <c>snip list -l -G</c>, as measured on eza 0.23.5.</summary>
[TestClass]
public sealed class EzaGridRowsTests
{
    private const string Grid = "6  a.txt    -  empty    -  src\n";
    private const string Table = "6 a.txt\n- empty\n- src\n";
    private static readonly string[] GridDetails = ["-l", "-G", "-I", "big.bin", "--no-permissions", "--no-user", "--no-time"];

    [TestMethod]
    [DataRow("80", null, Grid)]
    [DataRow("80", "0", Grid)]
    [DataRow("80", "+1", Grid)]
    [DataRow("80", "2", Table)]
    [DataRow("80", "100", Table)]
    [DataRow("24", "2", "6  a.txt    -  src\n-  empty\n")]
    [DataRow("24", "3", Table)]
    public void Run_GridRows_PrintsAShorterGridAsTheLongTable(string width, string? rows, string expected)
    {
        using EzaFixture fixture = new();
        if (rows is not null)
        {
            fixture.Environment["EZA_GRID_ROWS"] = rows;
        }

        (int exitCode, string output, _) = fixture.Run([.. GridDetails, "-w", width, fixture.Root]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Run_GridRowsNotReached_ShowsTheMountsTheGridLeavesOut()
    {
        using EzaFixture fixture = new();
        string real = new Tree.FileSystemDirectorySource((_, _) => new Metadata.EntryMetadata(Metadata.EntryKind.File, 0)).IdentityOf(fixture.PathOf("empty"));
        fixture.MountPoints.Add(new Metadata.MountPoint(real, "disk", "ext4"));
        fixture.Environment["EZA_GRID_ROWS"] = "9";

        (_, string output, _) = fixture.Run([.. GridDetails, "-w", "80", "-M", "-D", fixture.Root]);

        Assert.AreEqual("- empty [disk (ext4)]\n- src\n", output);
    }

    [TestMethod]
    [DataRow("EZA_GRID_ROWS", "x", "\"x\"", "invalid digit found in string", new[] { "-lG", "-w", "80" })]
    [DataRow("EXA_GRID_ROWS", "y", "\"y\"", "invalid digit found in string", new[] { "-lG", "-w", "80" })]
    [DataRow("EZA_GRID_ROWS", "", "\"\"", "cannot parse integer from empty string", new[] { "-lG" })]
    [DataRow("EZA_GRID_ROWS", "99999999999999999999", "\"99999999999999999999\"", "number too large to fit in target type", new[] { "-lG" })]
    [DataRow("EZA_GRID_ROWS", "a\"b\\", "\"a\\\"b\\\\\"", "invalid digit found in string", new[] { "-lG" })]
    [DataRow("EZA_GRID_ROWS", "x", "\"x\"", "invalid digit found in string", new[] { "-lGTaa" })]
    public void Run_InvalidGridRows_ExitsThree(string variable, string value, string quoted, string reason, string[] options)
    {
        using EzaFixture fixture = new();
        fixture.Environment[variable] = value;

        (int exitCode, string output, string error) = fixture.Run([.. options, fixture.Root]);

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"eza: set {variable} to the fewest lines a grid of -l -G must fill, a whole number, or unset it; its value {quoted} was refused: {reason}\n", error);
    }

    [TestMethod]
    public void Run_InvalidColumnsAndGridRows_ReportsColumns()
    {
        using EzaFixture fixture = new();
        fixture.Environment["COLUMNS"] = "y";
        fixture.Environment["EZA_GRID_ROWS"] = "x";

        (int exitCode, _, string error) = fixture.Run("-lG", fixture.Root);

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual("eza: set COLUMNS to the width to list in, a whole number of columns, or unset it; its value \"y\" was refused: invalid digit found in string\n", error);
    }

    [TestMethod]
    [DataRow("-l")]
    [DataRow("-G", "-w", "80")]
    [DataRow("-lG", "--code")]
    public void Run_InvalidGridRowsWithoutALongGrid_IsNotRead(params string[] options)
    {
        using EzaFixture fixture = new();
        fixture.Environment["EZA_GRID_ROWS"] = "x";

        (int exitCode, _, string error) = fixture.Run([.. options, fixture.Root]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
    }
}
