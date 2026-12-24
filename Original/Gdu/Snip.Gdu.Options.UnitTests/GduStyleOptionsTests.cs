namespace Snip.Gdu.Options;

/// <summary>What <see cref="GduOptions"/> says of the config file's <c>style</c> and <c>sorting</c>.</summary>
[TestClass]
public sealed class GduStyleOptionsTests
{
    [TestMethod]
    [DataRow("header.text-color", "#000000")]
    [DataRow("header.background-color", "#2479D0")]
    [DataRow("footer.text-color", "#000000")]
    [DataRow("footer.background-color", "#2479D0")]
    [DataRow("footer.number-color", "#FFFFFF")]
    [DataRow("result-row.number-color", "#e67100")]
    [DataRow("result-row.directory-color", "#3498db")]
    [DataRow("selected-row.text-color", "")]
    [DataRow("selected-row.background-color", "")]
    [DataRow("marked.text-color", "")]
    [DataRow("marked.background-color", "")]
    public void StyleColour_InNoFileOrEmpty_IsGdusDefault(string key, string expected)
    {
        string[] keys = key.Split('.');

        Assert.AreEqual(expected, Options("no-color: true\n").StyleColour(key));
        Assert.AreEqual(expected, Options("style:\n").StyleColour(key));
        Assert.AreEqual(expected, Options($"style: {{{keys[0]}: {{{keys[1]}: \"\"}}}}\n").StyleColour(key));
        Assert.AreEqual("\e x", Options($"style: {{{keys[0]}: {{{keys[1]}: \"\\e x\"}}}}\n").StyleColour(key));
    }

    [TestMethod]
    [DataRow("style: {use-old-size-bar: true}\n", true)]
    [DataRow("style: {use-old-size-bar: false}\n", false)]
    [DataRow("style: {}\n", false)]
    [DataRow("", false)]
    public void StyleFlag_IsOnOnlyWhenAFileSaysSo(string configuration, bool expected) =>
        Assert.AreEqual(expected, Options(configuration).StyleFlag("use-old-size-bar"));

    [TestMethod]
    [DataRow("sorting: {by: name, order: asc}\n", "name", "asc")]
    [DataRow("sorting: {by: nosuch, order: UP}\n", "nosuch", "UP")]
    [DataRow("sorting: ~\n", "", "")]
    [DataRow("", "", "")]
    public void Sorting_IsAsTheFileHasIt(string configuration, string by, string order)
    {
        GduOptions options = Options(configuration);

        Assert.AreEqual((by, order), (options.SortBy, options.SortOrder));
    }

    private static GduOptions Options(string configuration)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = configuration;
        return GduCommandLine.Parse(["--config-file", "c.yaml"], files).Options!;
    }
}
