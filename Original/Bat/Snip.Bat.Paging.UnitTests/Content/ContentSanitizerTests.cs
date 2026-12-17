using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins ContentSanitizer to bat 0.27.0's --sanitize=always output, measured from the binary.</summary>
[TestClass]
public sealed class ContentSanitizerTests
{
    [TestMethod]
    [DataRow("a\u0007b\u200Bc\u0085d\uFEFFe\u061Cf\u0627g\r\n", "a\uFFFDb\uFFFDc\uFFFDd\uFFFDe\uFFFDf\u0627g\r\n")]
    [DataRow("h\u000Bi\u000Cj\n", "h\uFFFDi\u000Cj\n")]
    [DataRow("\u001B[31mred\u001B[0m\tz\n", "\uFFFD[31mred\uFFFD[0m\tz\n")]
    [DataRow("a\rb\r", "a\uFFFDb\uFFFD")]
    [DataRow("\u0000\u007F\u009F\u00A0\u200A\u200F\u2010\u202A\u202E\u202F\u2066\u2069\u206A", "\uFFFD\uFFFD\uFFFD\u00A0\u200A\uFFFD\u2010\uFFFD\uFFFD\u202F\uFFFD\uFFFD\u206A")]
    public void Sanitize_Line_MatchesBat(string line, string expected)
    {
        Assert.AreEqual(expected, ContentSanitizer.Sanitize(line));
    }
}
