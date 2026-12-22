using System.Text;

namespace Snip.Ripgrep;

[TestClass]
public sealed class ReplacementTemplateTests
{
    // Measured with rg -r on a match with the groups 1 and name.
    [TestMethod]
    [DataRow("$1-${1}-$$", "<1>-<1>-$")]
    [DataRow("$name${name}x", "<name><name>x")]
    [DataRow("$1x ${01}", "<1x> <01>")]
    [DataRow("${} ${a b} ${a.b} ${+1} ${1 $ $-", "${} ${a b} ${a.b} ${+1} ${1 $ $-")]
    [DataRow("$\u00e9${\u00e9}", "$\u00e9${\u00e9}")]
    [DataRow("a$0b$$", "a<0b>$")]
    [DataRow("", "")]
    public void Expand_References_AreReadAsRipgrepReadsThem(string template, string expected) =>
        Assert.AreEqual(expected, Encoding.UTF8.GetString(new ReplacementTemplate(template).Expand(name => Encoding.UTF8.GetBytes($"<{name}>"))));
}
