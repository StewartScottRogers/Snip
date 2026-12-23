namespace Snip.Miller.Yaml.Scanning;

[TestClass]
public sealed class YamlTextBuilderTests
{
    /// <summary>The limit is lowered here from the longest .NET string, which a small compressed file may go past.</summary>
    [TestMethod]
    public void Append_MoreThanTheLimit_ThrowsInsteadOfOverflowing()
    {
        YamlTextBuilder text = new(100);
        string longest = new('x', 100);
        text.Append(System.Text.Encoding.UTF8.GetBytes(longest));

        YamlException exception = Assert.ThrowsExactly<YamlException>(() => text.Append((byte)'x'));

        Assert.AreEqual("yaml: the input holds a text of more than 100 bytes, which is too long", exception.Message);
        Assert.AreEqual(longest, text.ToString());
    }
}
