using System.Text.RegularExpressions;
using Snip.Api;

namespace Snip.Cookbook;

/// <summary>Runs recipe SNIP-RECIPE-0001, find the files changed in the last 24 hours, through <see cref="SnipClient"/>.</summary>
[TestClass]
public sealed class FindChangedWithin24HoursRecipeTests
{
    private const string FixturePlaceholder = "<fixture>";

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task Recipe0001_FixtureWithOneRecentAndOneOldFile_ListsOnlyTheRecentFile()
    {
        string recipe = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Recipes", "SNIP-RECIPE-0001.md"), TestContext.CancellationToken);
        string fixture = Directory.CreateTempSubdirectory("snip-recipe-0001-").FullName;
        try
        {
            DateTime now = DateTime.UtcNow;
            CreateFileChangedAt(Path.Combine(fixture, "recent.txt"), now.AddHours(-1));
            CreateFileChangedAt(Path.Combine(fixture, "old.txt"), now.AddHours(-48));

            string[] command = ReadBlock(recipe, "command").Split(' ');
            Assert.AreEqual("snip", command[0]);
            string[] arguments = [.. command.Skip(1).Select(argument => argument.Replace(FixturePlaceholder, fixture, StringComparison.Ordinal))];

            SnipResult result = await SnipClients.CreateDefault().RunAsync(arguments, cancellationToken: TestContext.CancellationToken);

            string expectedOutput = ReadBlock(recipe, "stdout")
                .Replace(FixturePlaceholder + "/", fixture + Path.DirectorySeparatorChar, StringComparison.Ordinal) + "\n";
            Assert.AreEqual(int.Parse(ReadBlock(recipe, "exit-code"), System.Globalization.CultureInfo.InvariantCulture), result.ExitCode, result.StandardError);
            Assert.AreEqual(expectedOutput, result.StandardOutput);
            Assert.AreEqual(string.Empty, result.StandardError);
        }
        finally
        {
            Directory.Delete(fixture, recursive: true);
        }
    }

    private static void CreateFileChangedAt(string path, DateTime modifiedUtc)
    {
        File.WriteAllText(path, "fixture\n");
        File.SetLastWriteTimeUtc(path, modifiedUtc);
    }

    /// <summary>Returns the trimmed body of the recipe's one fenced block whose info string is <paramref name="infoString"/>.</summary>
    private static string ReadBlock(string recipe, string infoString)
    {
        Match block = Regex.Match(recipe.ReplaceLineEndings("\n"), $"^```{Regex.Escape(infoString)}\\n(.*?)\\n```$", RegexOptions.Multiline | RegexOptions.Singleline);
        Assert.IsTrue(block.Success, $"The recipe has no ```{infoString} block.");
        return block.Groups[1].Value.Trim();
    }
}
