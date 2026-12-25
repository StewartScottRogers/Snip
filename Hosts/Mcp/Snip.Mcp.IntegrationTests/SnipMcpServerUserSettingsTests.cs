using System.Text.Json;

namespace Snip.Mcp;

/// <summary>ADR-0440: the built <c>snip-mcp</c>, started among configuration files and variables that would change or fail each call.</summary>
[TestClass]
public sealed class SnipMcpServerUserSettingsTests
{
    private static readonly (string Tool, string[] Arguments)[] Calls =
    [
        ("snip_view", ["a.csv"]),
        ("snip_search", ["1", "a.csv"]),
        ("snip_fuzzy", ["-f", "a"]),
        ("snip_disk", ["-np", "."]),
        ("snip_list", ["."]),
        ("snip_find", ["."]),
        ("snip_csv", ["csvcut", "-c", "1", "a.csv"]),
        ("snip_json", ["-n", "-c", "[1] | map(. + 1)"]),
        ("snip_data", ["--icsv", "--ojson", "cat", "a.csv"]),
    ];

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task SnipMcp_HostileConfigurationFilesAndVariables_AnswersEachCallAsWithoutThem()
    {
        string root = Directory.CreateTempSubdirectory("snip-mcp-").FullName;
        try
        {
            string home = Directory.CreateDirectory(Path.Join(root, "home")).FullName;
            string work = Directory.CreateDirectory(Path.Join(root, "work")).FullName;
            await File.WriteAllTextAsync(Path.Join(work, "a.csv"), "a,b\n1,2\n", TestContext.CancellationToken);
            IReadOnlyList<string> expected = await AnswerAsync(work);

            // Every folder of the user's, on any operating system. The hidden file of the working folder is in no listing.
            Directory.CreateDirectory(Path.Join(home, "fd"));
            await File.WriteAllTextAsync(Path.Join(home, "fd", "ignore"), "*\n", TestContext.CancellationToken);
            await File.WriteAllTextAsync(Path.Join(home, "options"), "--bogus\n", TestContext.CancellationToken);
            await File.WriteAllTextAsync(Path.Join(home, ".gdu.yaml"), "no-prefix: [\n", TestContext.CancellationToken);
            await File.WriteAllTextAsync(Path.Join(home, ".jq"), "def map(f): \"changed\";\n", TestContext.CancellationToken);
            await File.WriteAllTextAsync(Path.Join(home, ".mlrrc"), "no such flag\n", TestContext.CancellationToken);
            IReadOnlyList<string> actual = await AnswerAsync(
                work,
                ("HOME", home),
                ("USERPROFILE", home),
                ("APPDATA", home),
                ("XDG_CONFIG_HOME", home),
                ("BAT_CONFIG_PATH", Path.Join(home, "options")),
                ("BAT_PAGING", "always"),
                ("RIPGREP_CONFIG_PATH", Path.Join(home, "options")),
                ("RIPGREP_THREADS", "x"),
                ("FZF_DEFAULT_OPTS", "--bogus"),
                ("FZF_DEFAULT_OPTS_FILE", Path.Join(home, "options")),
                ("FZF_DEFAULT_COMMAND", "changed"),
                ("BLOCK_SIZE", "1"),
                ("COLUMNS", "x"),
                ("PYTHONIOENCODING", "utf-16"),
                ("JQ_COLORS", "bogus"));

            CollectionAssert.AreEqual(expected.ToArray(), actual.ToArray());
        }
        finally
        {
            await DeleteOnceFreeAsync(root);
        }
    }

    // Miller also reads the folder it is started in, which for a server is the folder of the project worked on.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task SnipMcp_MlrrcInTheWorkingFolder_IsNotRead()
    {
        string folder = Directory.CreateTempSubdirectory("snip-mcp-").FullName;
        try
        {
            await File.WriteAllTextAsync(Path.Join(folder, ".mlrrc"), "no such flag\n", TestContext.CancellationToken);
            using McpServerProcess server = McpServerProcess.StartIn(folder, TestContext.CancellationToken);

            JsonElement answer = await server.RequestAsync(McpServerProcess.CreateCall(1, "snip_data", """{"arguments":["cat"],"standardInput":"a=1\n"}"""));

            Assert.AreEqual("a=1\n", answer.GetProperty("structuredContent").GetProperty("standardOutput").GetString(), answer.GetRawText());
            Assert.AreEqual(0, await server.EndInputAsync());
        }
        finally
        {
            await DeleteOnceFreeAsync(folder);
        }
    }

    // The process the server keeps ready for a next call has the folder as its own, and ends a moment after the server.
    private async Task DeleteOnceFreeAsync(string folder)
    {
        while (true)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
                return;
            }
            catch (IOException) when (!TestContext.CancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50), TestContext.CancellationToken);
            }
        }
    }

    private async Task<IReadOnlyList<string>> AnswerAsync(string folder, params (string Name, string Value)[] variables)
    {
        using McpServerProcess server = McpServerProcess.StartIn(folder, TestContext.CancellationToken, variables);
        List<string> answers = [];
        foreach ((string tool, string[] arguments) in Calls)
        {
            string call = $$"""{"arguments":{{JsonSerializer.Serialize(arguments)}},"standardInput":"a\nb\n"}""";
            JsonElement content = (await server.RequestAsync(McpServerProcess.CreateCall(answers.Count + 1, tool, call))).GetProperty("structuredContent");
            Assert.AreEqual(0, content.GetProperty("exitCode").GetInt32(), $"{tool}: {content.GetRawText()}");
            Assert.AreEqual(string.Empty, content.GetProperty("standardError").GetString(), tool);
            answers.Add($"{tool}: {content.GetRawText()}");
        }

        Assert.AreEqual(0, await server.EndInputAsync());
        return answers;
    }
}
