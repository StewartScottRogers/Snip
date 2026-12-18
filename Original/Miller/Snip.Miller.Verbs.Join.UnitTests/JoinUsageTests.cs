namespace Snip.Miller.Verbs.Join;

/// <summary>Measured: <c>mlr join --help</c> prints 83 lines, 5,529 bytes, and exits 0.</summary>
[TestClass]
public sealed class JoinUsageTests
{
    [TestMethod]
    public void Text_IsMlrsUsage()
    {
        string text = JoinUsage.Text;

        Assert.HasCount(5529, text);
        Assert.StartsWith("Usage: mlr join [options]\nJoins records from specified left file name with records from all file names\n", text);
        Assert.Contains("\n--rp-list {prefix1,prefix2,...}      Prefixes for non-join fields by right input\n", text);
        Assert.Contains("\n                                     file. Tip: you can use --lk \"\": this means\n", text);
        Assert.EndsWith("Please see https://miller.readthedocs.io/en/latest/reference-verbs#join for more information\nincluding examples.\n", text);
        Assert.AreEqual(83, text.Count(character => character == '\n'));
        Assert.DoesNotContain("\r", text);
    }
}
