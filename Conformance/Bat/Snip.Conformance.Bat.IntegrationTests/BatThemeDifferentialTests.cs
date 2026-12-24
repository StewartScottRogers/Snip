using System.Text;

namespace Snip.Conformance.Bat;

/// <summary>
/// Runs <c>snip view</c> and the pinned bat 0.27.0 over the ways to choose and list a theme. Snip leaves out bat's DarkNeon
/// theme (ADR-0271): its list is compared with bat's without that name, and a run that asks for it with bat's for a name no theme has.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class BatThemeDifferentialTests
{
    private const string LeftOutTheme = "DarkNeon";
    private const string UnknownTheme = "nosuch";
    private const string ConfigFile = "config";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--list-themes")]
    [DataRow("--list-themes", "--decorations=always", "--theme=nosuch")]
    [DataRow("--list-themes", "--paging=always", "--pager=git stripspace")]
    public async Task ListThemes_IsBatsListWithoutDarkNeon(params string[] arguments)
    {
        ProcessResult bat = await RunAsync(FindBat(), arguments, null, string.Empty);
        ProcessResult snip = await RunAsync(SnipExecutablePath, ["view", .. arguments], null, string.Empty);

        string batList = Encoding.UTF8.GetString(bat.StandardOutput.Span);
        Assert.Contains($"\n{LeftOutTheme}\n", batList);
        AssertSame(bat with { StandardOutput = Encoding.UTF8.GetBytes(batList.Replace($"\n{LeftOutTheme}\n", "\n", StringComparison.Ordinal)) }, snip);
    }

    /// <summary>NAME stands for the theme's name: bat is given one no theme has, Snip that one and then DarkNeon.</summary>
    [TestMethod]
    [DataRow("--theme=NAME", null, "")]
    [DataRow("--theme-dark=NAME", null, "")]
    [DataRow("--theme=dark --theme-dark=NAME", null, "")]
    [DataRow("--theme-light=NAME", null, "")]
    [DataRow("--theme=light --theme-light=NAME", null, "")]
    [DataRow("--style=plain", "BAT_THEME", "")]
    [DataRow("--style=plain", "BAT_THEME_DARK", "")]
    [DataRow("--theme=dark", "BAT_THEME_DARK", "")]
    [DataRow("--theme=light", "BAT_THEME_LIGHT", "")]
    [DataRow("--style=plain", null, "--theme=NAME\n")]
    [DataRow("--style=plain", null, "--theme=dark\n--theme-dark=NAME\n")]
    [DataRow("--style=plain", null, "--theme=light\n--theme-light=NAME\n")]
    public async Task UnknownTheme_MatchesBat_AndDarkNeonIsOne(string options, string? variable, string config)
    {
        ProcessResult bat = await RunNamedAsync(FindBat(), [], UnknownTheme);

        AssertSame(bat, await RunNamedAsync(SnipExecutablePath, ["view"], UnknownTheme));
        string batErrors = Encoding.UTF8.GetString(bat.StandardError.Span);
        AssertSame(
            bat with { StandardError = Encoding.UTF8.GetBytes(batErrors.Replace(UnknownTheme, LeftOutTheme, StringComparison.Ordinal)) },
            await RunNamedAsync(SnipExecutablePath, ["view"], LeftOutTheme));

        Task<ProcessResult> RunNamedAsync(string program, string[] subcommand, string name) => RunAsync(
            program,
            [.. subcommand, "-f", .. options.Replace("NAME", name, StringComparison.Ordinal).Split(' '), "a.rs"],
            variable is null ? null : (variable, name),
            config.Replace("NAME", name, StringComparison.Ordinal));
    }

    private static string FindBat()
    {
        string? bat = UpstreamEnvironment.Find("bat", Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.ps1.");
        }

        return bat;
    }

    private static void AssertSame(ProcessResult expected, ProcessResult actual)
    {
        string differences = ProcessResultComparer.DescribeDifferences(expected, actual);
        Assert.AreEqual(string.Empty, differences, differences);
    }

    private async Task<ProcessResult> RunAsync(string program, IReadOnlyList<string> arguments, (string Name, string Value)? variable, string config)
    {
        Dictionary<string, string?> environment = new[]
        {
            "BAT_OPTS", "BAT_PAGER", "BAT_PAGING", "BAT_STYLE", "BAT_TABS", "BAT_THEME", "BAT_THEME_DARK", "BAT_THEME_LIGHT",
            "BAT_WIDTH", "NO_COLOR", "PAGER",
        }.ToDictionary(name => name, _ => (string?)null);
        environment["BAT_CONFIG_PATH"] = ConfigFile;
        environment["BAT_CONFIG_DIR"] = "no-config"; // Not the developer's own syntaxes, themes and cache.
        environment["BAT_CACHE_PATH"] = "no-cache";
        environment["COLORTERM"] = "truecolor";
        if (variable is not null)
        {
            environment[variable.Value.Name] = variable.Value.Value;
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-theme-");
        try
        {
            using FixtureTree tree = new FixtureTreeBuilder()
                .AddFile(ConfigFile, config)
                .AddFile("a.rs", "// sum\nfn main() {\n    println!(\"{}\", 1 + 2);\n}\n")
                .WriteTo(Path.Combine(temporary.FullName, "fixture"));
            ProcessCommand command = new(program, arguments, tree.RootPath) { Environment = environment };
            return await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
