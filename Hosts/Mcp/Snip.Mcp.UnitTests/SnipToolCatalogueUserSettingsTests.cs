using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>
/// ADR-0440: a call means the same whatever configuration files and option variables its user has. Each test sets variables of this
/// process, so none runs beside another; the variables that say where the home folder is lead to files that change the upstream's run.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class SnipToolCatalogueUserSettingsTests
{
    private const string HomeFolder = "HOME={home};USERPROFILE={home};APPDATA={home};XDG_CONFIG_HOME={home}";
    private const string StandardInput = "a\nba\n";

    private static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal)
    {
        ["work/a.txt"] = "a\nb\n",
        ["work/b.txt"] = "b,c\n1,2\n",
        ["home/bat.conf"] = "--decorations=always --color=never\n--style=numbers\n",
        ["home/rg.conf"] = "--files-with-matches\n",
        ["home/fzf.opts"] = "--tac --print-query\n",
        ["home/fd/ignore"] = "a.txt\n",
        ["home/.gdu.yaml"] = "no-prefix: true\nunknown: 1\n",
        ["home/.mlrrc"] = "ojson\n",
        ["home/.jq"] = "def map(f): \"changed\";\n",
    };

    private readonly Dictionary<string, string?> previousVariables = [];
    private string root = string.Empty;

    public required TestContext TestContext { get; set; }

    [TestInitialize]
    public void CreateFiles()
    {
        root = Directory.CreateTempSubdirectory("snip-mcp-").FullName;
        foreach ((string name, string text) in Files)
        {
            string path = Path.Join(root, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
    }

    [TestCleanup]
    public void RestoreVariablesAndDeleteFiles()
    {
        RestoreVariables();
        Directory.Delete(root, recursive: true);
    }

    [TestMethod]
    [DataRow("view", "BAT_CONFIG_PATH={home}/bat.conf", "{work}/a.txt")]
    [DataRow("view", "BAT_CONFIG_DIR={home};BAT_OPTS=--bogus", "{work}/a.txt")]
    [DataRow("view", "BAT_OPTS=--paging=always --pager=changed", "{work}/a.txt")]
    [DataRow("view", "BAT_PAGING=always", "{work}/a.txt")]
    [DataRow("view", "BAT_STYLE=bogus", "{work}/a.txt")]
    [DataRow("search", "RIPGREP_CONFIG_PATH={home}/rg.conf", "a", "{work}/a.txt")]
    [DataRow("search", "RIPGREP_THREADS=x", "a", "{work}")]
    [DataRow("fuzzy", "FZF_DEFAULT_OPTS=--bogus", "-f", "a")]
    [DataRow("fuzzy", "FZF_DEFAULT_OPTS_FILE={home}/fzf.opts", "-f", "a")]
    [DataRow("fuzzy", "FZF_DEFAULT_OPTS_FILE={home}/missing", "-f", "a")]
    [DataRow("disk", HomeFolder, "-np", "{work}")]
    [DataRow("disk", "BLOCK_SIZE=1", "-np", "{work}")]
    [DataRow("disk", "BLOCKSIZE=kB", "-np", "{work}")]
    [DataRow("list", "COLUMNS=x", "{work}")]
    [DataRow("list", "COLUMNS=80", "{work}")]
    [DataRow("list", "EXA_COLORS=*.txt=31", "--color=always", "{work}")]
    [DataRow("list", "LS_COLORS=*.txt=31", "--color=always", "{work}")]
    [DataRow("find", HomeFolder, ".", "{work}")]
    [DataRow("find", "LS_COLORS=*.txt=31", "--color=always", ".", "{work}")]
    [DataRow("csv", "PYTHONIOENCODING=utf-16", "csvcut", "-c", "1", "{work}/b.txt")]
    [DataRow("json", HomeFolder, "-n", "[1] | map(. + 1)")]
    [DataRow("json", "JQ_COLORS=bogus", "-n", "-C", "[1]")]
    [DataRow("data", HomeFolder, "--icsv", "cat", "{work}/b.txt")]
    [DataRow("data", "MLRRC={home}/.mlrrc", "--icsv", "cat", "{work}/b.txt")]
    [DataRow("data", "MLR_KEY_COLOR=208", "--icsv", "--ojson", "-C", "cat", "{work}/b.txt")]
    [DataRow("data", "MLR_OFMT=%.3lf", "-n", "put", "end{print 1/3}")]
    public void CallTool_UsersSettings_ChangeTheCommandButNotTheCall(string command, string variables, params string[] arguments)
    {
        string[] located = [.. arguments.Select(Locate)];
        SnipToolResult without = Call(command, located);

        SetVariables(variables);
        SnipToolResult with = Call(command, located);
        SnipToolResult atTheCommandLine = Run(command, located);

        Assert.AreEqual(without, with);
        Assert.AreNotEqual(without, atTheCommandLine, "The setting changes nothing, so this test shows nothing.");
        Assert.AreEqual(0, with.ExitCode, with.StandardError);
        Assert.AreEqual(string.Empty, with.StandardError);
    }

    [TestMethod]
    [DataRow("json", "-rn", "env.BAT_OPTS, $ENV.MLRRC")]
    [DataRow("data", "-n", "put", "end{print ENV[\"BAT_OPTS\"]; print ENV[\"MLRRC\"]}")]
    public void CallTool_ProgramThatPrintsTheEnvironment_ShowsTheUsersSettings(string command, params string[] arguments)
    {
        SetVariables("BAT_OPTS=one;MLRRC=two");

        SnipToolResult result = Call(command, arguments);

        Assert.AreEqual("one\ntwo\n", result.StandardOutput.ReplaceLineEndings("\n"), result.StandardError);
    }

    private static SnipToolResult Run(string command, string[] arguments)
    {
        ISnipCommand limited = CommandCatalogue.AllWithoutSideEffects.Single(candidate => candidate.Name == command);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = limited.Run(new SnipInvocation(arguments, new StringReader(StandardInput), output, error, CancellationToken.None));
        return new SnipToolResult(exitCode, output.ToString(), error.ToString(), IsError: false);
    }

    private SnipToolResult Call(string command, string[] arguments)
    {
        JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(arguments)}},"standardInput":{{JsonSerializer.Serialize(StandardInput)}}}""");
        return new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool("snip_" + command, call, TestContext.CancellationToken)!;
    }

    private string Locate(string text) => text
        .Replace("{home}", Path.Join(root, "home"), StringComparison.Ordinal)
        .Replace("{work}", Path.Join(root, "work"), StringComparison.Ordinal);

    private void SetVariables(string variables)
    {
        foreach (string variable in variables.Split(';'))
        {
            string[] parts = variable.Split('=', 2);
            previousVariables.TryAdd(parts[0], Environment.GetEnvironmentVariable(parts[0]));
            Environment.SetEnvironmentVariable(parts[0], Locate(parts[1]));
        }
    }

    private void RestoreVariables()
    {
        foreach ((string name, string? value) in previousVariables)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }
}
