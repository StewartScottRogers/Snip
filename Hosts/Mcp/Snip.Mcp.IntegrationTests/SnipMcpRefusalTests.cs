using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>
/// ADR-0187 on the built <c>snip-mcp</c>, over its real standard input and output: the routes whose options come from an
/// environment variable or a configuration file, and the one that looks a program up on the PATH.
/// </summary>
[TestClass]
public sealed class SnipMcpRefusalTests
{
    private const string ProgramRefused = "refused to start the program";

    private readonly string directory = Directory.CreateTempSubdirectory("snip-mcp-server-").FullName;

    public required TestContext TestContext { get; set; }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task Search_PreprocessorFromTheConfigurationFile_IsRefusedAndNoConfigSearches()
    {
        string input = WriteFile("in.txt", "needle\n");
        string config = WriteFile("ripgreprc", $"--pre\n{WriteFile("program.exe", "not a program")}\n");
        Dictionary<string, string> environment = new() { ["RIPGREP_CONFIG_PATH"] = config };

        JsonElement[] results = await CallAsync(environment, ("snip_search", ["needle", input]), ("snip_search", ["--no-config", "needle", input]));

        AssertRefused(results[0], ProgramRefused);
        AssertSucceeded(results[1], "needle\n");
    }

    // The gzip on this PATH is a text file: rg finds it and would start it.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task Search_CompressedFile_IsRefusedTheDecompressionProgram()
    {
        string programs = Directory.CreateDirectory(Path.Join(directory, "programs")).FullName;
        string gzip = Path.Join(programs, OperatingSystem.IsWindows() ? "gzip.exe" : "gzip");
        await File.WriteAllTextAsync(gzip, "not a program", TestContext.CancellationToken);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(gzip, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }

        string input = Path.Join(directory, "in.gz");
        await using (GZipStream compressed = new(File.Create(input), CompressionLevel.Fastest))
        {
            compressed.Write("needle\n"u8);
        }

        JsonElement[] results = await CallAsync(new() { ["PATH"] = programs }, ("snip_search", ["-z", "needle", input]));

        AssertRefused(Assert.ContainsSingle(results), ProgramRefused);
    }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task FindDiskAndData_AskedToRunOrWrite_AreRefusedAndThenStillRead()
    {
        string input = WriteFile("in.csv", "a,b\n1,2\n");
        string written = Path.Join(directory, "out");

        JsonElement[] results = await CallAsync(
            [],
            ("snip_find", ["csv", directory, "-x", "dotnet", "--version"]),
            ("snip_disk", ["-o", written, directory]),
            ("snip_data", ["--icsv", "--ojson", "put", "$c = system(\"dotnet --version\")", input]),
            ("snip_data", ["--icsv", "--ojson", "put", $"tee > \"{written.Replace('\\', '/')}\", $*", input]),
            ("snip_find", ["csv", directory]),
            ("snip_disk", ["-o", "-", directory]),
            ("snip_data", ["--icsv", "--ojsonl", "put", "$c = $a + $b", input]));

        AssertRefused(results[0], ProgramRefused);
        AssertRefused(results[1], "refused to write the file");
        AssertRefused(results[2], ProgramRefused);
        AssertRefused(results[3], "refused to write the file");
        AssertSucceeded(results[4], "in.csv");
        AssertSucceeded(results[5], "in.csv");
        AssertSucceeded(results[6], "\"c\": 3");
        Assert.IsFalse(File.Exists(written));
    }

    private static void AssertRefused(JsonElement result, string refusal)
    {
        JsonElement structured = result.GetProperty("structuredContent");
        StringAssert.Contains(structured.GetProperty("standardError").GetString()!, refusal);
        Assert.AreEqual(string.Empty, structured.GetProperty("standardOutput").GetString());
        Assert.AreEqual(2, structured.GetProperty("exitCode").GetInt32());
        Assert.IsTrue(result.GetProperty("isError").GetBoolean());
    }

    private static void AssertSucceeded(JsonElement result, string output)
    {
        JsonElement structured = result.GetProperty("structuredContent");
        Assert.AreEqual(string.Empty, structured.GetProperty("standardError").GetString());
        StringAssert.Contains(structured.GetProperty("standardOutput").GetString()!, output);
        Assert.AreEqual(0, structured.GetProperty("exitCode").GetInt32());
        Assert.IsFalse(result.GetProperty("isError").GetBoolean());
    }

    // dotnet is looked up on the PATH of this process, so a test may give the server a PATH of its own.
    private static Process StartServer(Dictionary<string, string> environment)
    {
        ProcessStartInfo start = new("dotnet", [Path.Combine(AppContext.BaseDirectory, "Snip.Mcp.dll")])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach ((string name, string value) in environment)
        {
            start.Environment[name] = value;
        }

        return Process.Start(start)!;
    }

    private async Task<JsonElement[]> CallAsync(Dictionary<string, string> environment, params (string Tool, string[] Arguments)[] calls)
    {
        using Process server = StartServer(environment);
        try
        {
            List<JsonElement> results = [];
            foreach ((string tool, string[] arguments) in calls)
            {
                string line = $$$"""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"{{{tool}}}","arguments":{"arguments":{{{JsonSerializer.Serialize(arguments)}}}}}}""";
                await server.StandardInput.WriteLineAsync(line.AsMemory(), TestContext.CancellationToken);
                await server.StandardInput.FlushAsync(TestContext.CancellationToken);
                string? answer = await server.StandardOutput.ReadLineAsync(TestContext.CancellationToken);
                Assert.IsNotNull(answer, "snip-mcp closed its output without answering.");
                results.Add(JsonElement.Parse(answer).GetProperty("result"));
            }

            server.StandardInput.Close();
            await server.WaitForExitAsync(TestContext.CancellationToken);
            Assert.AreEqual(0, server.ExitCode);
            return [.. results];
        }
        finally
        {
            if (!server.HasExited)
            {
                server.Kill(entireProcessTree: true);
            }
        }
    }

    private string WriteFile(string name, string text)
    {
        string path = Path.Join(directory, name);
        File.WriteAllText(path, text);
        return path;
    }
}
