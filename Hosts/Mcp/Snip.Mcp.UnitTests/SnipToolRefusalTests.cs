using System.IO.Compression;
using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.SideEffects;

namespace Snip.Mcp;

/// <summary>
/// ADR-0187: no tool starts a program or changes a file. The gate is the process's own, so it stays closed for every test here.
/// Each command below would leave a file named <c>marker</c>, <c>out</c> or <c>book_0.csv</c> if it were not refused.
/// </summary>
[TestClass]
public sealed class SnipToolRefusalTests
{
    private const string FileRefused = "refused to write the file";
    private const string ProgramRefused = "refused to start the program";

    private static readonly string Shell = OperatingSystem.IsWindows() ? "cmd" : "sh";
    private static readonly string ShellFlag = OperatingSystem.IsWindows() ? "/c" : "-c";

    private readonly string directory = Directory.CreateTempSubdirectory("snip-mcp-refusal-").FullName;

    [ClassInitialize]
    public static void CloseGate(TestContext context) => SideEffectGate.ForThisProcess.Close();

    [TestInitialize]
    public void WriteInputFiles()
    {
        File.WriteAllText(PathOf("in.csv"), "a,b\n1,2\n3,4\n");
        WriteWorkbook(PathOf("book.xlsx"));
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    [DataRow("-x")]
    [DataRow("-X")]
    [DataRow("--exec")]
    [DataRow("--exec-batch")]
    public void Find_RunningACommand_IsRefused(string option) =>
        AssertRefused("find", ProgramRefused, ["csv", directory, option, Shell, ShellFlag, WriteMarker()]);

    // --search-zip starts a program only when the PATH has one, so Snip.Mcp.IntegrationTests covers it, with a PATH of its own.
    [TestMethod]
    public void Search_Preprocessor_IsRefused() =>
        AssertRefused("search", ProgramRefused, ["--pre", ProgramOnDisk(), "needle", PathOf("in.csv")]);

    [TestMethod]
    [DataRow("-o")]
    [DataRow("--output-file")]
    public void Disk_ExportToANewFile_IsRefused(string option)
    {
        string path = PathOf("out");

        AssertRefused("disk", $"{FileRefused} \"{path}\"", [option, path, directory]);
    }

    [TestMethod]
    public void Disk_ExportOverAFile_IsRefusedAndLeavesIt() =>
        AssertRefused("disk", FileRefused, ["-o", PathOf("in.csv"), directory]);

    [TestMethod]
    public void Csv_WriteSheets_IsRefusedWithNoPartOfTheOutput() =>
        AssertRefused("csv", $"{FileRefused} \"{PathOf("book_0.csv")}\"", ["in2csv", "--write-sheets", "-", PathOf("book.xlsx")]);

    [TestMethod]
    [DataRow("$c = system(\"COMMAND\")", ProgramRefused)]
    [DataRow("$c = exec(\"SHELL\", [\"FLAG\", \"COMMAND\"])", ProgramRefused)]
    [DataRow("print | \"COMMAND\", $a", ProgramRefused)]
    [DataRow("tee | \"COMMAND\", $*", ProgramRefused)]
    [DataRow("tee > \"PATH\", $*", FileRefused)]
    [DataRow("tee >> \"PATH\", $*", FileRefused)]
    [DataRow("emit > \"PATH\", $*", FileRefused)]
    [DataRow("print > \"PATH\", $a", FileRefused)]
    [DataRow("dump > \"PATH\", $*", FileRefused)]
    public void Data_ExpressionThatRunsOrWrites_IsRefused(string expression, string refusal)
    {
        string complete = expression
            .Replace("COMMAND", WriteMarker().Replace("\\", "\\\\", StringComparison.Ordinal), StringComparison.Ordinal)
            .Replace("SHELL", Shell, StringComparison.Ordinal)
            .Replace("FLAG", ShellFlag, StringComparison.Ordinal)
            .Replace("PATH", PathOf("out").Replace('\\', '/'), StringComparison.Ordinal);

        AssertRefused("data", refusal, ["--icsv", "--ojson", "put", complete, PathOf("in.csv")]);
    }

    // snip fuzzy does not reach the finder yet (BL-383); what the finder will run its commands and write its files with refuses already.
    [TestMethod]
    public async Task Fuzzy_FindersProcessesAndTemporaryFiles_AreRefused()
    {
        FzfFinderRequest request = new(null!, null!, null!, Stream.Null);

        await Assert.ThrowsExactlyAsync<SideEffectRefusedException>(
            () => request.ProcessRunner.RunAsync(new FzfProcessRequest(FzfCommandLine.Of(Shell, ShellFlag, WriteMarker())), CancellationToken.None));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => request.TemporaryFiles.Create("text"));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => request.TemporaryFiles.Delete(PathOf("in.csv")));
        Assert.IsTrue(File.Exists(PathOf("in.csv")));
    }

    [TestMethod]
    public void EveryAffectedTool_UsedToRead_StillWorks()
    {
        AssertWorks("find", "in.csv", ["-e", "csv", ".", directory]);
        AssertWorks("search", "3,4", ["3", PathOf("in.csv")]);
        AssertWorks("disk", "in.csv", ["-o", "-", directory]);
        AssertWorks("csv", "a,b", ["in2csv", "-e", "utf-8", PathOf("in.csv")]);
        AssertWorks("csv", "x", ["in2csv", PathOf("book.xlsx")]);
        AssertWorks("data", "\"c\": 3", ["--icsv", "--ojson", "put", "$c = $a + $b", PathOf("in.csv")]);
    }

    [TestMethod]
    public void CallTool_CommandThatSwallowsTheRefusal_IsStillRefusedWithoutItsOutput()
    {
        FakeCommand command = new((_, invocation) =>
        {
            invocation.Output.Write("partial");
            Assert.ThrowsExactly<SideEffectRefusedException>(() => SideEffectGate.ForThisProcess.DeleteFile("kept"));
            return 0;
        });

        SnipToolResult? result = new SnipToolCatalogue([command]).CallTool("snip_sample", default, CancellationToken.None);

        Assert.AreEqual(
            new SnipToolResult(
                SnipToolCatalogue.RefusedExitCode,
                string.Empty,
                "snip_sample: refused to write the file \"kept\". This server never starts a program or changes a file, whether a call's arguments, an environment variable or a configuration file asks for it. Run snip sample at the command line instead.\n",
                IsError: true),
            result);
    }

    [TestMethod]
    public void ListTools_EveryCommand_SaysWhatIsRefused()
    {
        foreach (SnipTool tool in new SnipToolCatalogue(CommandCatalogue.AllWithReadOnlyDatabaseFiles).ListTools())
        {
            StringAssert.Contains(tool.Description, "never starts a program and never creates, changes or deletes a file", tool.Name);
        }
    }

    [TestMethod]
    [DataRow("snip_find", "--exec-batch")]
    [DataRow("snip_search", "--pre")]
    [DataRow("snip_disk", "--output-file")]
    [DataRow("snip_csv", "--write-sheets")]
    [DataRow("snip_data", "system and exec")]
    public void ListTools_CommandWithOptionsThatRunOrWrite_NamesThem(string toolName, string option)
    {
        SnipTool tool = new SnipToolCatalogue(CommandCatalogue.AllWithReadOnlyDatabaseFiles).ListTools().Single(listed => listed.Name == toolName);

        StringAssert.Contains(tool.Description, option);
    }

    private static SnipToolResult Call(string command, string[] arguments)
    {
        JsonElement json = JsonSerializer.SerializeToElement(new Dictionary<string, string[]> { ["arguments"] = arguments });
        return new SnipToolCatalogue(CommandCatalogue.AllWithReadOnlyDatabaseFiles).CallTool("snip_" + command, json, CancellationToken.None)!;
    }

    private static void AssertWorks(string command, string expected, string[] arguments)
    {
        SnipToolResult result = Call(command, arguments);

        Assert.AreEqual(string.Empty, result.StandardError, command);
        Assert.AreEqual(SnipExitCodes.Success, result.ExitCode, command);
        StringAssert.Contains(result.StandardOutput, expected, command);
        Assert.IsFalse(result.IsError, command);
    }

    private static void WriteWorkbook(string path)
    {
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        AddPart(archive, "[Content_Types].xml", """<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>""");
        AddPart(archive, "_rels/.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
        AddPart(archive, "xl/workbook.xml", """<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Data" sheetId="1" r:id="rId1"/></sheets></workbook>""");
        AddPart(archive, "xl/_rels/workbook.xml.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>""");
        AddPart(archive, "xl/worksheets/sheet1.xml", """<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><dimension ref="A1:A2"/><sheetData><row r="1"><c r="A1" t="inlineStr"><is><t>x</t></is></c></row><row r="2"><c r="A2"><v>1</v></c></row></sheetData></worksheet>""");
    }

    private static void AddPart(ZipArchive archive, string name, string text)
    {
        using StreamWriter writer = new(archive.CreateEntry(name).Open());
        writer.Write(text);
    }

    // Whatever the reason, the directory must be as it was: the same files, with the same bytes.
    private void AssertRefused(string command, string refusal, string[] arguments)
    {
        string before = Snapshot();

        SnipToolResult result = Call(command, arguments);

        StringAssert.StartsWith(result.StandardError, $"snip_{command}: {refusal}");
        Assert.AreEqual(string.Empty, result.StandardOutput);
        Assert.AreEqual(SnipToolCatalogue.RefusedExitCode, result.ExitCode);
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(before, Snapshot());
    }

    private string Snapshot() =>
        string.Join('\n', Directory.GetFiles(directory).Order(StringComparer.Ordinal).Select(file => $"{file} {Convert.ToHexString(File.ReadAllBytes(file))}"));

    private string WriteMarker() => $"echo x>{PathOf("marker")}";

    // rg looks a program up before it starts it, so this one is there; it is never started.
    private string ProgramOnDisk()
    {
        string path = PathOf("program.exe");
        File.WriteAllText(path, "not a program");
        return path;
    }

    private string PathOf(string name) => Path.Join(directory, name);
}
