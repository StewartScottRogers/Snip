using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class Pcre2ErrorTextTests
{
    [TestMethod]
    public void Describe_UnmappedError_WritesDotNetsMessageAndOffset()
    {
        RegexParseException exception = Assert.ThrowsExactly<RegexParseException>(() => new Regex("(?:a{2,1})"));

        string text = Pcre2ErrorText.Describe("(?:a{2,1})", exception);

        Assert.AreEqual($"rg: PCRE2: error compiling pattern at offset {exception.Offset}: {exception.Message}\n", text);
    }
}
