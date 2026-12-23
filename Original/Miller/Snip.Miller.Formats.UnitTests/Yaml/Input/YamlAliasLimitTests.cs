using Snip.Miller.Yaml;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>The shares are those of the YAML library inside mlr 6.24.0: 99% up to 400,000 nodes, falling to 10% at 4,000,000.</summary>
[TestClass]
public sealed class YamlAliasLimitTests
{
    // Counts the plain nodes, then aliased ones up to the number given or the error.
    private static int AliasedNodesTaken(YamlAliasLimit limit, int plain, int aliased)
    {
        limit.StartDocument();
        for (int count = 0; count < plain; count++)
        {
            limit.CountNode(isAliased: false, characters: 0);
        }

        for (int count = 0; count < aliased; count++)
        {
            try
            {
                limit.CountNode(isAliased: true, characters: 0);
            }
            catch (YamlException exception)
            {
                Assert.AreEqual("yaml: document contains excessive aliasing", exception.Message);
                return count;
            }
        }

        return aliased;
    }

    [TestMethod]
    [DataRow(0, 999, DisplayName = "no share is too much below 1,000 nodes")]
    [DataRow(99, 9_900)]
    [DataRow(4_000_000, 444_444)]
    public void CountNode_AliasedNodes_StopsAtTheLibrarysShare(int plain, int expected) =>
        Assert.AreEqual(expected, AliasedNodesTaken(new YamlAliasLimit(), plain, 1_000_000));

    [TestMethod]
    public void StartDocument_AfterAnother_CountsAnew()
    {
        YamlAliasLimit limit = new();

        Assert.AreEqual(999, AliasedNodesTaken(limit, 0, 999));
        Assert.AreEqual(999, AliasedNodesTaken(limit, 0, 2_000));
    }
}
