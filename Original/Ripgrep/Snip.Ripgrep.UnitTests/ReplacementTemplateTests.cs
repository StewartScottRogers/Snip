using System.Text;

namespace Snip.Ripgrep;

[TestClass]
public sealed class ReplacementTemplateTests
{
    [TestMethod]
    [DataRow("$0-${0}-$$", "hit-hit-$")]
    [DataRow("$00", "hit")]
    [DataRow("${0x $ $-", "${0x $ $-")]
    [DataRow("", "")]
    public void Expand_WholeMatchReferences_AreReplaced(string template, string expected)
    {
        Assert.IsTrue(ReplacementTemplate.IsSupported(template));
        Assert.AreEqual(expected, Encoding.UTF8.GetString(new ReplacementTemplate(template).Expand("hit"u8)));
    }

    [TestMethod]
    [DataRow("$1")]
    [DataRow("$0b")]
    [DataRow("${name}")]
    [DataRow("${}")]
    public void IsSupported_OtherGroups_AreNot(string template) => Assert.IsFalse(ReplacementTemplate.IsSupported(template));
}
