using System.Collections;

namespace Snip.ProgramStart;

[TestClass]
public sealed class WindowsSpawnTextsTests
{
    [TestMethod]
    [DataRow("plain", "plain")]
    [DataRow("", "\"\"")]
    [DataRow("a b", "\"a b\"")]
    [DataRow("a\tb", "\"a\tb\"")]
    [DataRow("a\nb", "a\nb")]
    [DataRow("a\u00A0b", "a\u00A0b")]
    [DataRow("a&b|c>%d", "a&b|c>%d")]
    [DataRow(@"C:\dir\", @"C:\dir\")]
    [DataRow(@"C:\a dir\", @"""C:\a dir\\""")]
    [DataRow("a\"b", @"a\""b")]
    [DataRow(@"a\""b", @"a\\\""b")]
    [DataRow(@"a\\ b", @"""a\\ b""")]
    [DataRow("\" & calc & \"", @"""\"" & calc & \""""")]
    public void CommandLineOf_WritesAnArgumentSoThatItIsReadAsItIs(string argument, string written) =>
        Assert.AreEqual("\"my tool\" " + written, WindowsSpawnTexts.CommandLineOf("my tool", [argument]));

    [TestMethod]
    public void CommandLineOf_NoArguments_IsTheNameInQuotes() =>
        Assert.AreEqual(@"""..\a dir\tool""", WindowsSpawnTexts.CommandLineOf(@"..\a dir\tool", []));

    [TestMethod]
    public void CommandLineOf_QuoteInTheName_Throws() =>
        Assert.ThrowsExactly<ArgumentException>(() => WindowsSpawnTexts.CommandLineOf("a\" b", []));

    [TestMethod]
    public void EnvironmentBlockOf_SetsTheAddedOverTheInheritedInTheOrderOfTheNames()
    {
        Hashtable inherited = new() { ["b"] = "1", ["C"] = "2", ["LessCharset"] = "old" };

        string block = WindowsSpawnTexts.EnvironmentBlockOf(inherited, new Dictionary<string, string> { ["LESSCHARSET"] = "UTF-8", ["a"] = "x" });

        Assert.AreEqual("a=x\0b=1\0C=2\0LessCharset=UTF-8\0\0", block);
    }
}
