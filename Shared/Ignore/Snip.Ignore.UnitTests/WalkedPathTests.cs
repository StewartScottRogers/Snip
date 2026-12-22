namespace Snip.Ignore;

/// <summary>
/// Expected answers were measured on ripgrep 16.0.0 with <c>--ignore-file</c>: those by segment on Windows, those by
/// text on Linux.
/// </summary>
[TestClass]
public sealed class WalkedPathTests
{
    [TestMethod]
    [DataRow("", "", DisplayName = "No directory")]
    [DataRow("s", "s/", DisplayName = "No separator at the end")]
    [DataRow("s//", "s//", DisplayName = "Separators at the end stay as they are")]
    public void From_ADirectory_EndsInASeparatorUnlessEmpty(string directory, string expected) =>
        Assert.AreEqual(expected, WalkedPath.From(directory));

    [TestMethod]
    [DataRow("s/", "/w", "s/", "s/")]
    [DataRow("././s/", "/w", "s/", "s/")]
    [DataRow("./././s/", "/w", "s/", "./s/", DisplayName = "Text loses ./ twice at most")]
    [DataRow(".//s/", "/w", "s/", "/s/")]
    [DataRow("./s/./t/", "/w", "s/./t/", "s/./t/", DisplayName = "What is left stays as it is written")]
    [DataRow("/w/s/", "/w", "s/", "s/")]
    [DataRow("/w//s/", "/w", "s/", "/s/")]
    [DataRow("/r//./w/s/", "/r/w", "s/", "/r//./w/s/")]
    [DataRow("/w2/", "/w", "/w2/", "/w2/", DisplayName = "A longer name is another directory")]
    [DataRow("/", "/w", "/", "/", DisplayName = "Above the working directory")]
    [DataRow("/s/", "/", "s/", "s/", DisplayName = "The working directory is the root")]
    [DataRow("c:/w/s/", "C:/w", "s/", "c:/w/s/", DisplayName = "A drive in the other case")]
    [DataRow("C:/W/s/", "C:/w", "C:/W/s/", "C:/W/s/", DisplayName = "A name in the other case")]
    public void RelativeTo_AWalkedPath_TakesTheWorkingDirectoryOffItsFront(string path, string workingDirectory, string bySegment, string byText)
    {
        Assert.AreEqual(bySegment, WalkedPath.RelativeTo(path, workingDirectory, comparesSegments: true));
        Assert.AreEqual(byText, WalkedPath.RelativeTo(path, workingDirectory, comparesSegments: false));
    }
}
