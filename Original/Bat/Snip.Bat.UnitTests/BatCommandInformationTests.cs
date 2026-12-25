using System.Security.Cryptography;
using System.Text;
using Snip.Bat.Syntax.Selection.Catalogue;

namespace Snip.Bat;

/// <summary>The information options. The help texts and completion scripts are pinned by the length and SHA-256 of the
/// bytes the pinned bat 0.27.0 (Windows x64) printed to a file, measured 2026-12-18.</summary>
public sealed partial class BatCommandTests
{
    [TestMethod]
    [DataRow("--version")]
    [DataRow("-V")]
    [DataRow("--version --help")]
    public void Run_Version_PrintsBatsVersion(string arguments)
    {
        BatRunResult result = new BatTestSystem().Run(arguments.Split(' '));

        Assert.AreEqual(new BatRunResult(0, "bat 0.27.0 (a1a7917)\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("--help", 13212, "55285686393fc68d5325657408010835f809560a9072cef33b824d9945e51393")]
    [DataRow("-h", 3015, "49bb6c4694e3c7e24478353c9a3052ea709daf6b6a112a144456aa90325bff11")]
    public void Run_Help_PrintsBatsHelp(string option, int length, string sha256)
    {
        BatRunResult result = new BatTestSystem().Run("--paging=never", option, "a.txt");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Error);
        AssertMeasured(result.Output, length, sha256);
        StringAssert.StartsWith(result.Output, option == "-h" ? "A cat(1) clone with wings.\n" : "A cat(1) clone with syntax highlighting and Git integration.\n");
    }

    [TestMethod]
    [DataRow("bash", 5681, "5fe988b1e9682a6b39d52f57f374d2695cf33eda5bd8e70ff9632d415d11bd0b")]
    [DataRow("fish", 11299, "75dace65898cfca1ff6049516dc3b510ea0ac4fc8ab24831c9edc970235fbb72")]
    [DataRow("zsh", 7090, "e6f4c8c08ee37e1f854f8cbe148d695c8b0edc31c48a86ade504e7de9ad3089a")]
    [DataRow("ps1", 19125, "c8bd6715504a9ccf4ddc76b7eaa7d668767f775cf717b8e951432c6152fd7c42")]
    public void Run_CompletionOnWindows_PrintsBatsScriptWithCrlfLines(string shell, int length, string sha256)
    {
        BatRunResult result = new BatTestSystem { Windows = true }.Run("--completion", shell);

        Assert.AreEqual(0, result.ExitCode);
        AssertMeasured(result.Output, length, sha256);
    }

    [TestMethod]
    [DataRow("bash")]
    [DataRow("fish")]
    [DataRow("zsh")]
    [DataRow("ps1")]
    public void Run_CompletionElsewhere_PrintsTheSameScriptWithLfLines(string shell)
    {
        string windows = new BatTestSystem { Windows = true }.Run("--completion", shell).Output;

        BatRunResult result = new BatTestSystem().Run("--completion", shell);

        Assert.AreEqual(new BatRunResult(0, windows.Replace("\r\n", "\n", StringComparison.Ordinal), string.Empty), result);
        Assert.DoesNotContain("\r", result.Output);
    }

    [TestMethod]
    public void Run_ListLanguages_PrintsTheLanguageListForBatsMapping()
    {
        BatTestSystem system = new();
        system.Variables["HOME"] = "/h/me";

        BatRunResult result = system.Run("--list-languages");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(LanguageList.Format(BatAssets.BuiltIn.Catalogue, BatAssets.BuiltIn.BuiltinRules(system.MappingPlatform, system.Variables.GetValueOrDefault)), result.Output);
        StringAssert.Contains(result.Output, "\nRust:rs,*.ron\n");
        StringAssert.Contains(result.Output, "Git Config:gitconfig,.gitconfig,.gitmodules,/h/me/.config/git/config\n");
    }

    [TestMethod]
    public void Run_ListLanguagesWithAMapping_ListsTheMappedGlob()
    {
        BatRunResult result = new BatTestSystem().Run("-L", "--map-syntax", "*.foo:Rust");

        StringAssert.Contains(result.Output, "\nRust:rs,*.foo,*.ron\n");
    }

    // The measured list without its DarkNeon line (ADR-0271).
    [TestMethod]
    public void Run_ListThemes_PrintsTheThemeNamesAloneWithoutDarkNeon()
    {
        BatRunResult result = new BatTestSystem().Run("--list-themes");

        Assert.AreEqual(0, result.ExitCode);
        AssertMeasured(result.Output, 353, "ed131b1213e59810b1093d6f6c042b9fdc54a87bee6c17d92aab47fdcc9ed81e");
    }

    [TestMethod]
    public void Run_ListThemesDecorated_MarksTheDefaults()
    {
        BatRunResult result = new BatTestSystem().Run("--list-themes", "--decorations=always", "--theme=Nord");

        StringAssert.Contains(result.Output, "\nNord (default)\n");
        StringAssert.Contains(result.Output, "\nMonokai Extended (default dark)\n");
    }

    [TestMethod]
    public void Run_Directories_PrintTheirPaths()
    {
        BatTestSystem system = new();

        Assert.AreEqual(new BatRunResult(0, Path.Combine("/config/bat", "config") + "\n", string.Empty), system.Run("--config-file"));
        Assert.AreEqual(new BatRunResult(0, "/config/bat\n", string.Empty), system.Run("--config-dir"));
        Assert.AreEqual(new BatRunResult(0, "/cache/bat\n", string.Empty), system.Run("--cache-dir"));
    }

    [TestMethod]
    public void Run_DirectoryVariables_MoveThePaths()
    {
        BatTestSystem system = new();
        system.Variables["BAT_CONFIG_DIR"] = "/c";
        system.Variables["BAT_CACHE_PATH"] = "/k";

        Assert.AreEqual(Path.Combine("/c", "config") + "\n", system.Run("--config-file").Output);
        Assert.AreEqual("/c\n", system.Run("--config-dir").Output);
        Assert.AreEqual("/k\n", system.Run("--cache-dir").Output);
        system.Variables["BAT_CONFIG_PATH"] = "/p/conf";
        Assert.AreEqual("/p/conf\n", system.Run("--config-file").Output);
    }

    private static void AssertMeasured(string output, int length, string sha256)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(output);
        Assert.AreEqual(length, bytes.Length);
        Assert.AreEqual(sha256, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }
}
